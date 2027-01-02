using System.Globalization;
using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Host.Input;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Production;

namespace AltOverview;

// Hold Alt: every farm is outlined (green growing, yellow ready to harvest, red when something is wrong) and every farm and machine near the
// camera gets a small label with its state: growth or work progress, and in red what is wrong (no water, an empty input, output full).
// Display only; it reads the snapshot the screen shows and changes nothing
sealed class AltOverlay(ModKeyAction key) : IUiExtension
{
    const float Range = 4000;        // only machines this close to the camera's focus get a label
    const int MaxLabels = 160;
    const float TextH = 33.3f, CharW = 7.2f, BarH = 7, BarMinW = 90;   // pixels on a 1080p screen

    static readonly Vector4 Good = new(0.45f, 0.85f, 0.35f, 0.85f), Ready = new(0.95f, 0.80f, 0.25f, 0.9f), Bad = new(0.95f, 0.25f, 0.2f, 0.95f),
        Idle = new(0.6f, 0.6f, 0.6f, 0.5f);

    const long ReadEveryMs = 250;    // the states are read again this often while Alt is held
    const int RevealFrames = 20;     // everything is on screen after about this many frames

    // One farm, machine or prisoner. Outline: null for prisoners, who only get a label
    sealed record Item(string Id, Vector3 Position, Vector4? Outline, string Name, string State, string Text, float? Progress, string BarStyle, bool Near);

    // Built by the frame callback, drawn by the overlay; both run on the host's thread
    readonly List<(Item Item, Vector2 At)> _labels = [];
    readonly List<Vector4> _colours = [];                 // the outline colours in use, since the first use of each costs the most
    readonly Dictionary<string, float> _widths = new(StringComparer.Ordinal);
    List<Item> _items = [], _prisoners = [];
    int _shown, _tries;
    long _readAt;
    bool _held, _warm;
    float _widthsFor;
    string _style = "", _track = "", _barGood = "", _barReady = "", _barBad = "";

    public string Id => "altoverview";

    public void Attach(ModContext context) => context.AddFrame(Frame);

    public void Register(UiRegistration registration)
    {
        _style = registration.RegisterStyle("altlabel", new UiStyle
        {
            Background = new Vector4(0.05f, 0.04f, 0.035f, 0.78f), Text = new Vector4(0.93f, 0.91f, 0.86f, 1), TextAlign = "Center",
            FontName = "Kenshi_StandardFont_Medium", TextScale = 0.9f,
        });
        _track = registration.RegisterStyle("alttrack", new UiStyle { Background = new Vector4(0.05f, 0.04f, 0.035f, 0.78f) });
        _barGood = registration.RegisterStyle("altbargood", new UiStyle { Background = Good with { W = 1 } });
        _barReady = registration.RegisterStyle("altbarready", new UiStyle { Background = Ready with { W = 1 } });
        _barBad = registration.RegisterStyle("altbarbad", new UiStyle { Background = Bad with { W = 1 } });
        registration.Contribute(UiSlots.Overlay, Build);
    }

    void Frame(ModFrame frame)
    {
        bool wanted = key.Keys.Count > 0 ? key.Held : frame.Alt;
        if (!wanted || frame.TextInputFocused || frame.TitleOpen || frame.BuildModeActive || frame.ModalOpen)
        {
            if (_held)
            {
                _held = false;
                _labels.Clear();
                _colours.Clear();
                (_items, _prisoners, _shown) = ([], [], 0);
            }
            if (!_warm && !frame.TitleOpen) WarmUp(frame);
            return;
        }

        long now = Environment.TickCount64;
        if (!_held || now - _readAt >= ReadEveryMs)
        {
            if (!_held) _shown = 0;
            (_held, _readAt) = (true, now);
            Read(frame);
        }

        // Nearest first, a few more each frame, and at most one new outline colour a frame. All at once would stop the game for a moment
        int most = Math.Min(_items.Count, _shown + Math.Max(3, _items.Count / RevealFrames));
        bool added = false;
        while (_shown < most)
        {
            var colour = _items[_shown].Outline!.Value;
            if (!_colours.Contains(colour))
            {
                if (added) break;
                added = true;
                _colours.Add(colour);
            }
            _shown++;
        }

        _labels.Clear();
        int shown = Math.Min(_shown, _items.Count);
        for (int i = 0; i < shown; i++)
        {
            var item = _items[i];
            frame.Outline(item.Id, item.Outline!.Value);
            if (item.Near && _labels.Count < MaxLabels) Place(frame, item);
        }
        foreach (var prisoner in _prisoners) Place(frame, prisoner);   // last, so they draw on top
    }

    void Place(ModFrame frame, Item item)
    {
        if (frame.Project(item.Position + new Vector3(0, 25, 0)) is { } at) _labels.Add((item, at));
    }

    // Reads the state of everything once, nearest to the camera first
    void Read(ModFrame frame)
    {
        var snapshot = frame.Snapshot;
        var focus = frame.CameraTarget;
        var machines = new Dictionary<string, List<MachineSnapshot>>(StringComparer.Ordinal);
        foreach (var m in snapshot.Machines)
        {
            if (!Wanted(m)) continue;
            if (machines.TryGetValue(m.Site, out var here)) here.Add(m);
            else machines[m.Site] = [m];
        }

        var found = new List<(float Distance, MachineSnapshot Machine, BuildingSnapshot Building)>(machines.Count);
        foreach (var b in snapshot.Buildings)
        {
            if (machines.Count == 0) break;
            if (!machines.Remove(b.Id, out var here) || !b.Complete || b.Owner != snapshot.Viewer.Faction) continue;      // not another clan's
            float distance = Vector3.Distance(b.Position, focus);
            foreach (var m in here) found.Add((distance, m, b));
        }
        found.Sort((x, y) => x.Distance.CompareTo(y.Distance));

        var items = new List<Item>(found.Count);
        foreach (var (distance, machine, building) in found)
        {
            var (state, outline, text) = Describe(machine, snapshot.Research);
            items.Add(MakeItem(building.Id, building.Position, outline, building.CustomName is { Length: > 0 } custom ? custom : building.Name, state, text,
                Progress(machine, snapshot.Research), text == Bad ? _barBad : text == Ready ? _barReady : _barGood, distance <= Range));
        }
        _items = items;
        _prisoners = Prisoners(snapshot, focus);
    }

    static bool Wanted(MachineSnapshot m) => !m.IsContainer && !m.IsStorage && m.Function != Meitou.Data.World.WorldLights.LightFunction
        && (m.Farm is not null || m.Operable || m.IsAutomatic || m.Inputs.Count > 0 || m.Power is { Kind: PowerKind.Generator or PowerKind.Battery });

    static Item MakeItem(string id, Vector3 position, Vector4? outline, string name, string state, Vector4 colour, float? progress, string bar, bool near) =>
        new(id, position, outline, name, state, $"{name}\n{Hex(colour)}{state}", progress, bar, near);

    // The game makes what it needs for outlines when the first one is drawn, which stops it for a moment. So while the save is still loading, one
    // machine in view gets an outline nobody can see (strength 0)
    void WarmUp(ModFrame frame)
    {
        if (_tries++ % 60 == 0) Read(frame);
        foreach (var item in _items)
        {
            if (!item.Near) break;
            if (frame.Project(item.Position) is null) continue;
            frame.Outline(item.Id, Good with { W = 0 });
            _shown++;
            break;
        }
        if (_shown < 30 && _tries < 1200) return;
        (_items, _prisoners, _shown, _warm) = ([], [], 0, true);
    }

    // Your prisoners, when the Recruit mod is loaded too: it leaves this list in the process, read each time since either mod may load first
    List<Item> Prisoners(WorldSnapshot snapshot, Vector3 focus)
    {
        var items = new List<Item>();
        if (AppDomain.CurrentDomain.GetData("sivert.recruit.prisoners.get") is not
            Func<IReadOnlyList<(CharacterId Who, string Name, int Mode, bool Approved, bool Out, float Hunger, float Loyalty, float Despair, float HoursLeft)>> list) return items;
        foreach (var p in list())
        {
            if (snapshot.Cages.FirstOrDefault(c => c.Occupant == p.Who) is not { } cage || Vector3.Distance(cage.Position, focus) > Range) continue;
            bool ready = p.HoursLeft == 0;
            var colour = ready ? Ready : p.Out ? Bad : Good;
            string state = ready ? "Ready to join" : $"{(p.Out ? "Passed out  " : "")}Loyalty {p.Loyalty:0}%  Despair {p.Despair:0}%";
            items.Add(MakeItem("", cage.Position, null, p.Name, state, colour, Math.Max(p.Loyalty, p.Despair) / 100, ready ? _barReady : p.Out ? _barBad : _barGood, true));
        }
        return items;
    }

    // The state line, its outline colour and its text colour. Broken and power come first (a machine with no power does nothing else), then
    // farms by water, harvest and growth, generators and batteries by what they make or hold, then machines by status
    static (string State, Vector4 Colour, Vector4 Text) Describe(MachineSnapshot m, ResearchSnapshot research)
    {
        string making = Making(m, research);
        if (m.Broken) return ("Broken", Bad, Bad);

        if (m.Power is { } power)
        {
            switch (power.Kind)
            {
                case PowerKind.Consumer when power.Demand > 0:
                    if (!power.PowerOn) return ("Switched off", Idle, Idle);
                    if (power.NoTown || power.Granted <= 0.001f) return ("No power", Bad, Bad);
                    break;
                case PowerKind.Generator:
                    return Generator(m, power);
                case PowerKind.Battery:
                    int charge = power.Store > 0 ? (int)(Math.Clamp(power.Charge / power.Store, 0, 1) * 100) : 0;
                    return ($"Charge {charge}%", charge == 0 ? Bad : charge < 20 ? Ready : Good, charge == 0 ? Bad : charge < 20 ? Ready : Good);
            }
        }

        string low = m.Power is { Kind: PowerKind.Consumer, Demand: > 0 } p && p.Granted < p.Demand * 0.99f
            ? $"  low power {(int)(p.Granted / p.Demand * 100)}%" : "";

        if (m.Farm is { } f)
        {
            float span = 1 - f.Start;
            int growth = (int)Math.Clamp(span > 0.001f ? (f.Growth - f.Start) / span * 100 : f.Growth * 100, 0, 100);
            if (f.Status == FarmStatus.NoWater || !f.Watered) return ($"No water  ({growth}%)", Bad, Bad);
            string picked = f.Plants > 0 ? $" {f.Harvested}/{f.Plants}" : "";
            if (f.Status == FarmStatus.OutputFull) return ("Farm storage full: haul to storage" + picked, Bad, Bad);
            if (f.Status == FarmStatus.Harvest) return ((m.Operators > 0 ? "Harvesting" : "Ready to harvest") + picked, Ready, Ready);
            return ($"Growing {growth}%" + low, Good, low.Length > 0 ? Ready : Good);
        }

        // A bench nobody works at says it's empty, also when everything it needs is there
        if (m.Status == 0 && m.Operators == 0 && !m.IsAutomatic && (m.Function == ResearchBench || m.Craft is not null))
        {
            if (m.Function == ResearchBench ? research.Queue.Count == 0 : m.Craft is not { Queue.Count: > 0 }) return ("Nothing queued", Idle, Idle);
            if (m.Function == ResearchBench || !m.Inputs.Any(Empty)) return ("No worker", Ready, Ready);
        }

        string workers = m.MaxOperators > 0 && m.Operable ? $"  {m.Operators}/{m.MaxOperators}" : "";
        switch (m.Status)
        {
            case 0 when m.Operable && m.Operators > 0:
                // An empty input but someone still at it: the work already paid for (research, a craft) carries on
                return (making + workers + low, Good, low.Length > 0 ? Ready : Good);
            case 0:
                var empty = m.Inputs.Where(Empty).Select(i => i.Name).Distinct().ToList();
                return (empty.Count > 0 ? "Empty: " + string.Join(", ", empty) : "Empty", Bad, Bad);
            case 1:
                return ("Output full", Bad, Bad);
            case 2:
                bool unworked = m.Operable && m.Operators == 0 && !m.IsAutomatic;
                if (unworked) return ("No worker", Ready, Ready);
                if (m.Function == ResearchBench || m.Craft is { Queue.Count: > 0 }) return (making + workers + low, Good, low.Length > 0 ? Ready : Good);
                string progress = m.Output is { } o ? $" {(int)(Math.Clamp(o.Fill, 0, 1) * 100)}%" : "";
                return ("Working" + progress + workers + low, Good, low.Length > 0 ? Ready : Good);
            default:
                return ("Idle" + workers + low, Idle, Idle);
        }
    }

    const int ResearchBench = 3;

    static bool Empty(MachineSlotView i) => i.Count == 0 && i.Fill <= 0.001f && !i.Idle;

    // What a bench is on: "Researching Hydroponics 40%", "Making Fragment Axe 62%", or plain "Working"
    static string Making(MachineSnapshot m, ResearchSnapshot research)
    {
        if (m.Function == ResearchBench)
            return research.Queue.Count > 0 ? $"Researching {research.Queue[0].Name} {Percent(research.Queue[0].Progress)}" : "Researching";
        return m.Craft is { Queue: { Count: > 0 } queue } ? $"Making {queue[0].Name} {Percent(queue[0].Progress)}" : "Working";
    }

    static string Percent(float share) => $"{(int)(Math.Clamp(share, 0, 1) * 100)}%";

    // How far along it is, 0 to 1, for the bar under the label: the item on a bench, the research, a machine's next unit, a farm's growth or
    // harvest, a battery's charge. Null when there is nothing under way
    static float? Progress(MachineSnapshot m, ResearchSnapshot research)
    {
        if (m.Broken) return null;
        if (m.Power is { Kind: PowerKind.Battery } battery) return battery.Store > 0 ? battery.Charge / battery.Store : null;
        if (m.Power is { Kind: PowerKind.Generator }) return null;
        if (m.Farm is { } f)
        {
            if (f.Status is FarmStatus.Harvest or FarmStatus.OutputFull) return f.Plants > 0 ? (float)f.Harvested / f.Plants : null;
            float span = 1 - f.Start;
            return span > 0.001f ? (f.Growth - f.Start) / span : f.Growth;
        }
        if (m.Function == ResearchBench) return research.Queue.Count > 0 ? research.Queue[0].Progress : null;
        if (m.Craft is { } craft) return craft.Queue.Count > 0 ? craft.Queue[0].Progress : null;
        return m.Status == 2 && m.Output is { } o ? o.Fill : null;
    }

    // A generator: switched off, out of fuel, out of its wind range, or what it makes against its rating
    static (string State, Vector4 Colour, Vector4 Text) Generator(MachineSnapshot m, PowerView power)
    {
        if (!power.PowerOn || m.Wind is { PowerOn: false }) return ("Switched off", Idle, Idle);
        if (m.Wind is { } wind)
        {
            if (wind.Range is { } range && wind.Speed < range.Min || wind.Share <= 0.001f) return ("No wind", Bad, Bad);
            if (wind.Range is { } r && wind.Speed > r.Max) return ("Too windy", Ready, Ready);
        }
        else if (!power.Fueled) return ("No fuel", Bad, Bad);

        string made = power.Rated > 0 ? $"Power {power.Output:0}/{power.Rated:0}" : $"Power {power.Output:0}";
        return (made, Good, Good);
    }

    static string Hex(Vector4 c) => "#" + string.Concat(new[] { c.X, c.Y, c.Z }.Select(v => ((int)(Math.Clamp(v, 0, 1) * 255)).ToString("X2", CultureInfo.InvariantCulture)));

    // The text's width in the label font, measured by the game (falls back to an estimate) and remembered, since the same labels come back each frame
    float Width(UiFrameContext frame, string text)
    {
        if (_widths.TryGetValue(text, out float width)) return width;
        try { width = frame.Measure(text, "Kenshi_StandardFont_Medium", 0.9f).X; }
        catch (Exception) { width = text.Length * CharW; }
        if (_widths.Count > 2000) _widths.Clear();
        return _widths[text] = width;
    }

    // How tall two lines of label text are, and how much bigger that is than on a 1080p screen. The game makes the text bigger on larger screens
    // and with the interface scale, so everything around it has to follow
    static (float Text, float Scale) Size(UiFrameContext frame)
    {
        float text = 0;
        try { text = frame.Measure("A\nA", "Kenshi_StandardFont_Medium", 0.9f).Y; }
        catch (Exception) { }
        if (text <= 0) text = TextH * MathF.Max(1, frame.Viewport.Height / 1080);
        return (text, text / TextH);
    }

    UiNode Build(UiFrameContext frame)
    {
        var vp = frame.Viewport;
        if (_labels.Count == 0) return new UiNode("altoverview") { Placement = new UiPlacement(vp.Width, vp.Height, vp.X, vp.Y), Pickable = false, Visible = false };
        var (text, s) = Size(frame);
        if (text != _widthsFor)
        {
            _widthsFor = text;
            _widths.Clear();
        }
        float labelH = MathF.Ceiling(text + 2 * s), barH = MathF.Round(BarH * s), line = MathF.Round(3 * s), pad = 6 * s;
        var root = new UiNode("altoverview") { Placement = new UiPlacement(vp.Width, vp.Height, vp.X, vp.Y), Pickable = false,
            Animated = true };   // laid out every frame while shown, so the labels follow the camera smoothly (else ~20 times a second)
        for (int i = 0; i < _labels.Count; i++)
        {
            var (l, at) = _labels[i];
            float w = MathF.Max(MathF.Max(Width(frame, l.Name), Width(frame, l.State)) + 16 * s, l.Progress is null ? 0 : BarMinW * s);
            float x = at.X - vp.X - w / 2, y = at.Y - vp.Y - labelH - (l.Progress is null ? 0 : barH);
            if (x + w < 0 || y + labelH < 0 || x > vp.Width || y > vp.Height) continue;
            root.Children.Add(new UiNode("l" + i, UiNodeKind.Label)
            {
                Placement = new UiPlacement(w, labelH, x, y), Style = _style, Pickable = false, Animated = true,
                Text = l.Text,
            });
            if (l.Progress is not { } progress) continue;
            float full = w - 2 * pad, done = full * Math.Clamp(progress, 0, 1);
            root.Children.Add(new UiNode("t" + i) { Placement = new UiPlacement(w, barH, x, y + labelH), Style = _track, Pickable = false, Animated = true });
            if (done >= 1)
                root.Children.Add(new UiNode("b" + i) { Placement = new UiPlacement(done, line, x + pad, y + labelH), Style = l.BarStyle, Pickable = false, Animated = true });
        }
        return root;
    }
}
