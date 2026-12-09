using System.Diagnostics;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using SkiaSharp;

namespace CircleCapture;

internal sealed class MarkupWindow : Window
{
    private readonly TaskCompletionSource<Point[]?> _stroke = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly DrawingSurface _canvas;
    private readonly Border _hint;
    private readonly TextBlock _hintText;
    private readonly Grid _layout;
    private readonly bool _isEnglish;
    private bool _closed;

    public MarkupWindow(Bitmap preview, PixelRect captureBounds, bool isEnglish)
    {
        _isEnglish = isEnglish;
        Title = ModText.WindowTitle(isEnglish);
        WindowDecorations = WindowDecorations.None;
        CanResize = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Background = Brushes.Transparent;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];

        var center = new PixelPoint(captureBounds.X + captureBounds.Width / 2, captureBounds.Y + captureBounds.Height / 2);
        var screen = Screens.ScreenFromPoint(center) ?? Screens.Primary;
        var workArea = screen?.WorkingArea ?? captureBounds;
        var dpiScale = screen?.Scaling ?? 1;
        var fit = Math.Min(1, Math.Min((double)workArea.Width / captureBounds.Width,
            (double)workArea.Height / captureBounds.Height));
        var width = captureBounds.Width * fit;
        var height = captureBounds.Height * fit;
        Width = width / dpiScale;
        Height = height / dpiScale;
        Position = new PixelPoint(
            Math.Clamp(captureBounds.X, workArea.X, workArea.Right - (int)width),
            Math.Clamp(captureBounds.Y, workArea.Y, workArea.Bottom - (int)height));

        _canvas = new DrawingSurface(preview, points => _stroke.TrySetResult(points));
        _hintText = new TextBlock { Text = ModText.DrawHint(isEnglish), Foreground = Brushes.White, FontSize = 13 };
        _hint = new Border
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Color.FromArgb(224, 24, 24, 27)),
            Padding = new Thickness(10, 5),
            IsHitTestVisible = false,
            Child = _hintText
        };
        Content = _layout = new Grid { Children = { _canvas, _hint } };
        KeyDown += (_, e) =>
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Cancel();
        };
        _canvas.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsRightButtonPressed) return;
            e.Handled = true;
            Cancel();
        };
        Closed += (_, _) =>
        {
            _closed = true;
            _stroke.TrySetResult(null);
        };
    }

    public async Task<ConfirmedCapture?> PickAsync(SKImage image, SendPreferences preferences,
        QuickRequestStore quickRequests, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var interaction = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        void CancelOnClosed(object? sender, EventArgs args) => interaction.Cancel();
        Closed += CancelOnClosed;
        using var registration = cancellationToken.Register(() => Dispatcher.UIThread.Post(Cancel));
        try
        {
            Show();
            Activate();
            if (await _stroke.Task is not { } points) return null;

            var selection = await Task.Run(() => AnnotatedImage.Encode(image, points), interaction.Token);
            interaction.Token.ThrowIfCancellationRequested();
            using var png = new MemoryStream(selection.Png, writable: false);
            using var confirmation = new Bitmap(png);
            _canvas.ShowConfirmation(confirmation);
            try
            {
                var question = string.Empty;
                if (preferences.AutomaticallySend)
                {
                    await WaitForAutomaticSendAsync(preferences.DelaySeconds, interaction.Token);
                }
                else
                {
                    _hint.IsVisible = false;
                    var bounds = selection.Selection;
                    var area = new Rect((double)bounds.X / image.Width, (double)bounds.Y / image.Height,
                        (double)bounds.Width / image.Width, (double)bounds.Height / image.Height);
                    question = await WaitForManualSendAsync(area, quickRequests, interaction.Token);
                }
                _hint.IsVisible = false;
                await AnimateConfirmationExitAsync(interaction.Token);
                interaction.Token.ThrowIfCancellationRequested();
                return new ConfirmedCapture(selection, question);
            }
            finally
            {
                _canvas.ShowConfirmation(null);
            }
        }
        catch (OperationCanceledException) when (interaction.IsCancellationRequested)
        {
            return null;
        }
        finally
        {
            Closed -= CancelOnClosed;
            Cancel();
        }
    }

    private async Task WaitForAutomaticSendAsync(decimal seconds, CancellationToken cancellationToken)
    {
        var total = TimeSpan.FromSeconds((double)seconds);
        var timer = Stopwatch.StartNew();
        for (var remaining = total; remaining > TimeSpan.Zero; remaining = total - timer.Elapsed)
        {
            var displayedSeconds = Math.Ceiling(remaining.TotalSeconds * 10) / 10;
            _hintText.Text = ModText.AutoSendCountdown(_isEnglish, displayedSeconds);
            await Task.Delay(remaining < TimeSpan.FromMilliseconds(100) ? remaining : TimeSpan.FromMilliseconds(100),
                cancellationToken);
        }
    }

    private async Task<string> WaitForManualSendAsync(Rect selection, QuickRequestStore quickRequests,
        CancellationToken cancellationToken)
    {
        var composer = new CaptureComposer(selection, quickRequests, _isEnglish, Cancel);
        _layout.Children.Add(composer);
        try
        {
            return await composer.WaitForSendAsync(cancellationToken);
        }
        finally
        {
            _layout.Children.Remove(composer);
        }
    }

    private Task AnimateConfirmationExitAsync(CancellationToken cancellationToken)
    {
        var animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(240),
            Easing = new CubicEaseInOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0),
                    Setters =
                    {
                        new Setter(ScaleTransform.ScaleXProperty, 1d),
                        new Setter(ScaleTransform.ScaleYProperty, 1d),
                        new Setter(OpacityProperty, 1d)
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(0.35),
                    Setters = { new Setter(OpacityProperty, 0.95d) }
                },
                new KeyFrame
                {
                    Cue = new Cue(1),
                    Setters =
                    {
                        new Setter(ScaleTransform.ScaleXProperty, 0.86d),
                        new Setter(ScaleTransform.ScaleYProperty, 0.86d),
                        new Setter(OpacityProperty, 0d)
                    }
                }
            }
        };
        _canvas.RenderTransform = new ScaleTransform();
        return animation.RunAsync(_canvas, cancellationToken);
    }

    private void Cancel()
    {
        if (!_closed) Close();
    }

    private sealed class DrawingSurface(Bitmap preview, Action<Point[]> finish) : Control
    {
        private static readonly IBrush Shade = new SolidColorBrush(Color.FromArgb(43, 0, 0, 0));
        private static readonly Pen Shadow = new(new SolidColorBrush(Color.FromArgb(46, 0, 0, 0)), 11,
            lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        private static readonly Pen Stroke = new(new SolidColorBrush(Color.FromArgb(220, 239, 252, 255)), 9,
            lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        private static readonly IBrush TipCyan = CreateTipGlow(Color.FromRgb(94, 240, 255));
        private static readonly IBrush TipPink = CreateTipGlow(Color.FromRgb(255, 135, 226));
        private static readonly IBrush TipLime = CreateTipGlow(Color.FromRgb(221, 255, 153));
        private static readonly IBrush TipCore = CreateTipGlow(Colors.White);
        private readonly List<Point> _points = [];
        private IPointer? _pointer;
        private Bitmap? _confirmation;
        private bool _submitted;

        public void ShowConfirmation(Bitmap? bitmap)
        {
            _confirmation = bitmap;
            InvalidateVisual();
        }

        public override void Render(DrawingContext context)
        {
            var bounds = new Rect(Bounds.Size);
            context.DrawImage(_confirmation ?? preview, bounds);
            if (_confirmation is not null) return;
            context.FillRectangle(Shade, bounds);
            if (_points.Count > 1)
            {
                var path = new StreamGeometry();
                using (var figure = path.Open())
                {
                    figure.BeginFigure(_points[0], false);
                    foreach (var point in _points.Skip(1)) figure.LineTo(point);
                    figure.EndFigure(false);
                }
                context.DrawGeometry(null, Shadow, path);
                context.DrawGeometry(null, Stroke, path);
            }

            if (_pointer is null) return;
            var tip = _points[^1];
            context.DrawEllipse(TipCyan, null, tip + new Vector(-1, -4), 10, 10);
            context.DrawEllipse(TipPink, null, tip + new Vector(-4, 2), 9, 9);
            context.DrawEllipse(TipLime, null, tip + new Vector(4, 1), 9, 9);
            context.DrawEllipse(TipCore, null, tip, 5, 5);
        }

        private static RadialGradientBrush CreateTipGlow(Color color)
        {
            return new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(color, 0),
                    new GradientStop(Color.FromArgb(160, color.R, color.G, color.B), 0.42),
                    new GradientStop(Color.FromArgb(0, color.R, color.G, color.B), 1)
                }
            };
        }

        protected override void OnPointerEntered(PointerEventArgs e)
        {
            base.OnPointerEntered(e);
            Cursor ??= new Cursor(StandardCursorType.Cross);
        }

        protected override void OnPointerPressed(PointerPressedEventArgs e)
        {
            if (_submitted || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || _pointer is not null) return;
            _pointer = e.Pointer;
            _points.Clear();
            _points.Add(Clamp(e.GetPosition(this)));
            e.Pointer.Capture(this);
            InvalidateVisual();
        }

        protected override void OnPointerMoved(PointerEventArgs e)
        {
            if (e.Pointer != _pointer) return;
            _points.Add(Clamp(e.GetPosition(this)));
            InvalidateVisual();
        }

        protected override void OnPointerReleased(PointerReleasedEventArgs e)
        {
            if (e.Pointer != _pointer || e.InitialPressMouseButton != MouseButton.Left) return;
            _points.Add(Clamp(e.GetPosition(this)));
            _pointer = null;
            e.Pointer.Capture(null);
            if (_points.All(point => point == _points[0]))
            {
                _points.Clear();
                InvalidateVisual();
                return;
            }

            _submitted = true;
            Cursor = Cursor.Default;
            InvalidateVisual();
            finish(_points.Select(p => new Point(p.X / Bounds.Width, p.Y / Bounds.Height)).ToArray());
        }

        private Point Clamp(Point point) =>
            new(Math.Clamp(point.X, 0, Bounds.Width), Math.Clamp(point.Y, 0, Bounds.Height));
    }
}

internal sealed record ConfirmedCapture(AnnotatedImage Image, string Question);
