using Meitou.Modding;

namespace AltOverview;

// Alt overview: hold Alt (or the key set in the game) to see every farm outlined and a label over each farm, machine, generator and battery near the camera with its state:
// growth or work progress, and in red what is wrong (no water, an empty input, no power, storage full)
public sealed class AltOverviewMod : IMod
{
    public void Initialize(ModContext context)
    {
        // The player picks a key under Settings, Controls. The game has Alt for itself, so it can't be the default there: no key set means Alt
        var key = context.AddKeyAction("show", "Show the overview (Alt if unbound)", _ => { });
        var overlay = new AltOverlay(key);
        overlay.Attach(context);
        context.AddUi(overlay);
    }
}
