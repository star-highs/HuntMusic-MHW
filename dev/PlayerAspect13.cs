using System;
using System.Drawing;

internal partial class MusicSite
{
    private float ratio13;
    internal float AspectRatio13()
    {
        try
        {
            if (bus == null) bus = new ScreenBus();
            if (bus.Fresh(0)) ratio13 = bus.mem.ReadSingle(Aspect13.Offset);
        }
        catch (Exception) {} // The standalone window also works without the overlay.
        return ratio13;
    }

    private int[] HudView13(Rectangle client)
    {
        Aspect13.Fit(client.Width, client.Height, AspectRatio13(), out float w, out float h);
        return new[] { (int)Math.Round(w), (int)Math.Round(h) };
    }
}
