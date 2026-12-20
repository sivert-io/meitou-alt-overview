using Meitou.Modding;

namespace AltOverview;

// Alt overview: hold Alt to see every farm outlined and a label over each farm, machine, generator and battery near the camera with its state:
// growth or work progress, and in red what is wrong (no water, an empty input, no power, storage full)
public sealed class AltOverviewMod : IMod
{
    public void Initialize(ModContext context)
    {
        var overlay = new AltOverlay();
        overlay.Attach(context);
        context.AddUi(overlay);
    }
}
