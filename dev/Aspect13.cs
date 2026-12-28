// Compiled into both the player and World. Offset 1948 is the aligned gap between
// Overlay22's path (48 + at most 1899 bytes) and the controls at offset 1952.
internal static class Aspect13
{
    internal const long Offset = 1948;
    internal const float Standard = 16f / 9, Wide = 21f / 9;

    // Keep the original camera tolerances. A cutscene or a zero/NaN matrix
    // must not make the live panel jump to the other layout.
    internal static int Mode(float ratio)
    {
        if (System.Math.Abs(ratio / Standard - 1) <= .055f) return 16;
        if (System.Math.Abs(ratio / Wide - 1) <= .055f) return 21;
        return 0;
    }

    internal static void Fit(float width, float height, float ratio, out float w, out float h)
    {
        w = width;
        h = height;
        if (width <= 0 || height <= 0 || Mode(ratio) == 0 ||
            System.Math.Abs(width / (height * ratio) - 1) < .045f) return;
        w = System.Math.Min(width, height * ratio);
        h = System.Math.Min(height, width / ratio);
    }
}
