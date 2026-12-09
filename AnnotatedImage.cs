using Avalonia;
using SkiaSharp;

namespace CircleCapture;

internal sealed record AnnotatedImage(byte[] Png, PixelRect Selection)
{
    public static AnnotatedImage Encode(SKImage image, IReadOnlyList<Point> points)
    {
        var borderWidth = Math.Clamp(Math.Min(image.Width, image.Height) / 320f, 1.5f, 6f);
        var minimumSpan = (int)Math.Ceiling(borderWidth * 8);
        var (left, right) = FitAxis(points.Min(p => p.X), points.Max(p => p.X), image.Width, minimumSpan);
        var (top, bottom) = FitAxis(points.Min(p => p.Y), points.Max(p => p.Y), image.Height, minimumSpan);
        var bounds = new SKRect(left, top, right, bottom);
        var corner = borderWidth * 3;
        var imageBounds = SKRect.Create(image.Width, image.Height);

        using var surface = SKSurface.Create(new SKImageInfo(image.Width, image.Height));
        var canvas = surface.Canvas;
        canvas.DrawImage(image, 0, 0, new SKSamplingOptions());

        canvas.Save();
        canvas.ClipRect(bounds, SKClipOperation.Difference, antialias: true);
        using var shade = new SKPaint { Color = new SKColor(0, 0, 0, 68) };
        canvas.DrawRect(imageBounds, shade);

        // Keep the colored glow outside the selection so the selected pixels stay at their original brightness.
        using var colors = SKShader.CreateLinearGradient(
            new SKPoint(left, top), new SKPoint(right, bottom),
            [new SKColor(255, 174, 86, 224), new SKColor(246, 102, 165, 224),
             new SKColor(155, 121, 255, 224), new SKColor(77, 207, 255, 224)],
            null, SKShaderTileMode.Clamp);
        using var blur = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, borderWidth * 2);
        using var glow = new SKPaint
        {
            IsAntialias = true,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = borderWidth * 5,
            Shader = colors,
            MaskFilter = blur
        };
        canvas.DrawRoundRect(bounds, corner, corner, glow);
        canvas.Restore();

        using var border = new SKPaint
        {
            IsAntialias = true,
            Color = SKColors.White,
            Style = SKPaintStyle.Stroke,
            StrokeWidth = borderWidth
        };
        canvas.DrawRoundRect(bounds, corner, corner, border);

        using var marked = surface.Snapshot();
        using var png = marked.Encode(SKEncodedImageFormat.Png, 100);
        return new AnnotatedImage(png.ToArray(), new PixelRect(left, top, right - left, bottom - top));
    }

    private static (int near, int far) FitAxis(double start, double end, int pixelLimit, int minimumSpan)
    {
        var near = (int)Math.Floor(start * pixelLimit);
        var far = (int)Math.Ceiling(end * pixelLimit);
        var span = Math.Min(pixelLimit, Math.Max(far - near, minimumSpan));
        near = Math.Clamp(near - (span - (far - near)) / 2, 0, pixelLimit - span);
        return (near, near + span);
    }
}
