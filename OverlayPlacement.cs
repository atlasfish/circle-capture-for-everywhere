using Avalonia;

namespace CircleCapture;

internal static class OverlayPlacement
{
    public static PixelRect Fit(PixelRect capture, PixelRect display, PixelRect workArea)
    {
        // Preserve alignment with the captured window, including full-screen windows.
        if (capture.X >= display.X && capture.Y >= display.Y &&
            capture.Right <= display.Right && capture.Bottom <= display.Bottom)
            return capture;

        var scale = Math.Min(1, Math.Min((double)workArea.Width / capture.Width,
            (double)workArea.Height / capture.Height));
        var width = Math.Clamp((int)Math.Round(capture.Width * scale), 1, workArea.Width);
        var height = Math.Clamp((int)Math.Round(capture.Height * scale), 1, workArea.Height);
        return new PixelRect(
            Math.Clamp(capture.X, workArea.X, workArea.Right - width),
            Math.Clamp(capture.Y, workArea.Y, workArea.Bottom - height),
            width, height);
    }
}
