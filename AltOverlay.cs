using System.Globalization;
using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Production;

namespace AltOverview;

// Hold Alt: every farm is outlined (green growing, yellow ready to harvest, red when something is wrong) and every farm and machine near the
// camera gets a small label with its state: growth or work progress, and in red what is wrong (no water, an empty input, output full).
// Display only; it reads the snapshot the screen shows and changes nothing
sealed class AltOverlay : IUiExtension
{
    const float Range = 4000;        // only machines this close to the camera's focus get a label
    const int MaxLabels = 160;
    const float LabelH = 34, CharW = 7.2f;

    static readonly Vector4 Good = new(0.45f, 0.85f, 0.35f, 0.85f), Ready = new(0.95f, 0.80f, 0.25f, 0.9f), Bad = new(0.95f, 0.25f, 0.2f, 0.95f),
        Idle = new(0.6f, 0.6f, 0.6f, 0.5f);

    sealed record Label(Vector2 At, string Name, string State, string Colour);

    // Built by the frame callback, drawn by the overlay; both run on the host's thread
    List<Label> _labels = [];
    WorldSnapshot? _cachedFor;
    List<(MachineSnapshot Machine, BuildingSnapshot Building)> _machines = [];
    string _style = "";

    public string Id => "altoverview";

    public void Attach(ModContext context) => context.AddFrame(Frame);

    public void Register(UiRegistration registration)
    {
        _style = registration.RegisterStyle("altlabel", new UiStyle
        {
            Background = new Vector4(0.05f, 0.04f, 0.035f, 0.78f), Text = new Vector4(0.93f, 0.91f, 0.86f, 1), TextAlign = "Center",
            FontName = "Kenshi_StandardFont_Medium", TextScale = 0.9f,
        });
        registration.Contribute(UiSlots.Overlay, Build);
    }

    void Frame(ModFrame frame)
    {
        if (!frame.Alt || frame.TextInputFocused || frame.TitleOpen || frame.BuildModeActive || frame.ModalOpen)
        {
            if (_labels.Count > 0) _labels = [];
            return;
        }

        var snapshot = frame.Snapshot;
        if (!ReferenceEquals(snapshot, _cachedFor))
        {
            _cachedFor = snapshot;
            var buildings = new Dictionary<string, BuildingSnapshot>(StringComparer.Ordinal);
            foreach (var b in snapshot.Buildings) buildings.TryAdd(b.Id, b);
            _machines = [.. snapshot.Machines
                .Where(m => !m.IsContainer && !m.IsStorage && m.Function != Meitou.Data.World.WorldLights.LightFunction && (m.Farm is not null || m.Operable || m.IsAutomatic || m.Inputs.Count > 0
                    || m.Power is { Kind: PowerKind.Generator or PowerKind.Battery }))
                .Select(m => (Machine: m, Building: buildings.GetValueOrDefault(m.Site)))
                .Where(x => x.Building is { Complete: true })
                .Select(x => (x.Machine, x.Building!))];
        }

        var focus = frame.CameraTarget;
        var labels = new List<Label>();
        foreach (var (machine, building) in _machines.OrderBy(x => Vector3.DistanceSquared(x.Building.Position, focus)))
        {
            var (state, colour, outline) = Describe(machine);
            if (machine.Farm is not null || colour == Bad) frame.Outline(building.Id, colour);

            if (labels.Count >= MaxLabels || Vector3.Distance(building.Position, focus) > Range) continue;
            if (frame.Project(building.Position + new Vector3(0, 25, 0)) is not { } at) continue;
            string hex = Hex(outline);
            labels.Add(new Label(at, building.CustomName is { Length: > 0 } custom ? custom : building.Name, state, hex));
        }
        _labels = labels;
    }

    // The state line, its outline colour and its text colour. Broken and power come first (a machine with no power does nothing else), then
    // farms by water, harvest and growth, generators and batteries by what they make or hold, then machines by status
    static (string State, Vector4 Colour, Vector4 Text) Describe(MachineSnapshot m)
    {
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

        string workers = m.MaxOperators > 0 && m.Operable ? $"  {m.Operators}/{m.MaxOperators}" : "";
        switch (m.Status)
        {
            case 0 when m.Operable && m.Operators > 0:
                // An empty input but someone still at it: the work already paid for (research, a craft) carries on
                return ((m.Function == 3 ? "Researching" : "Working") + workers + low, Good, low.Length > 0 ? Ready : Good);
            case 0:
                var empty = m.Inputs.Where(i => i.Count == 0 && i.Fill <= 0.001f && !i.Idle).Select(i => i.Name).Distinct().ToList();
                return (empty.Count > 0 ? "Empty: " + string.Join(", ", empty) : "Empty", Bad, Bad);
            case 1:
                return ("Output full", Bad, Bad);
            case 2:
                bool unworked = m.Operable && m.Operators == 0 && !m.IsAutomatic;
                if (unworked) return ("No worker", Idle, Ready);
                if (m.Function == 3) return ("Researching" + workers + low, Good, low.Length > 0 ? Ready : Good);
                string progress = m.Output is { } o ? $" {(int)(Math.Clamp(o.Fill, 0, 1) * 100)}%" : "";
                return ("Working" + progress + workers + low, Good, low.Length > 0 ? Ready : Good);
            default:
                return ("Idle" + workers + low, Idle, Idle);
        }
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

    // The text's width in the label font, measured by the game (falls back to an estimate)
    static float Width(UiFrameContext frame, string text)
    {
        try { return frame.Measure(text, "Kenshi_StandardFont_Medium", 0.9f).X; }
        catch (Exception) { return text.Length * CharW; }
    }

    UiNode Build(UiFrameContext frame)
    {
        var vp = frame.Viewport;
        var root = new UiNode("altoverview") { Placement = new UiPlacement(vp.Width, vp.Height, vp.X, vp.Y), Pickable = false, Visible = _labels.Count > 0,
            Animated = _labels.Count > 0 };   // laid out every frame while shown, so the labels follow the camera smoothly (else ~20 times a second)
        for (int i = 0; i < _labels.Count; i++)
        {
            var l = _labels[i];
            float w = MathF.Max(Width(frame, l.Name), Width(frame, l.State)) + 16;
            float x = l.At.X - vp.X - w / 2, y = l.At.Y - vp.Y - LabelH;
            if (x + w < 0 || y + LabelH < 0 || x > vp.Width || y > vp.Height) continue;
            root.Children.Add(new UiNode("l" + i, UiNodeKind.Label)
            {
                Placement = new UiPlacement(w, LabelH, x, y), Style = _style, Pickable = false, Animated = true,
                Text = $"{l.Name}\n{l.Colour}{l.State}",
            });
        }
        return root;
    }
}
