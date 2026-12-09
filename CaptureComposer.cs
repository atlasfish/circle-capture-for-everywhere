using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;

namespace CircleCapture;

internal sealed class CaptureComposer : Panel
{
    private const double MaxComposerWidth = 448;
    private const double Inset = 12;
    private const double Gap = 9;

    private static readonly IBrush Surface = new SolidColorBrush(Color.FromArgb(222, 24, 30, 39));
    private static readonly IBrush Field = new SolidColorBrush(Color.FromArgb(32, 245, 249, 255));
    private static readonly IBrush Edge = new SolidColorBrush(Color.FromArgb(67, 212, 230, 250));
    private static readonly IBrush Text = new SolidColorBrush(Color.FromRgb(242, 248, 255));
    private static readonly IBrush Primary = new SolidColorBrush(Color.FromRgb(191, 230, 252));
    private static readonly IBrush PrimaryText = new SolidColorBrush(Color.FromRgb(16, 39, 55));

    private readonly Rect _selection;
    private readonly QuickRequestStore _store;
    private readonly bool _isEnglish;
    private readonly TaskCompletionSource<string> _result = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly WrapPanel _chips = new() { ItemSpacing = 6, LineSpacing = 6 };
    private readonly TextBox _question;
    private readonly TextBlock _notice = new() { Foreground = Text, IsVisible = false, TextWrapping = TextWrapping.Wrap };
    private readonly ContentControl _body = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly Grid _inputRow;
    private readonly Border _surface;
    private QuickRequest[] _requests;

    public CaptureComposer(Rect selection, QuickRequestStore store, bool isEnglish, Action cancelCapture)
    {
        _selection = selection;
        _store = store;
        _isEnglish = isEnglish;
        _requests = store.Load(isEnglish);
        _question = MakeInput(ModText.AskPlaceholder(isEnglish), ModText.AskAccessibleName(isEnglish));

        var send = IconButton(ModText.SendLabel(isEnglish), "M3,11 L19,3 L15,19 L11,12 Z M11,12 L19,3", primary: true);
        send.IsDefault = true;
        send.Click += (_, _) => _result.TrySetResult(_question.Text ?? string.Empty);
        var cancel = IconButton(ModText.CancelLabel(isEnglish), "M5,5 L15,15 M15,5 L5,15");
        cancel.Click += (_, _) => cancelCapture();
        _inputRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 6 };
        Grid.SetColumn(cancel, 1);
        Grid.SetColumn(send, 2);
        _inputRow.Children.Add(_question);
        _inputRow.Children.Add(cancel);
        _inputRow.Children.Add(send);
        _body.Content = _inputRow;

        var shortcuts = new ScrollViewer
        {
            MaxHeight = 90,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _chips
        };
        _surface = new Border
        {
            Background = Surface,
            BorderBrush = Edge,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(15),
            Padding = new Thickness(10),
            BoxShadow = BoxShadows.Parse("0 8 24 0 #70000000"),
            Child = new ThemeVariantScope
            {
                RequestedThemeVariant = ThemeVariant.Dark,
                Child = new ScrollViewer
                {
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = new StackPanel { Spacing = 8, Children = { shortcuts, _body, _notice } }
                }
            }
        };
        Children.Add(_surface);
        RebuildChips();
    }

    public Task<string> WaitForSendAsync(CancellationToken cancellationToken)
    {
        FocusInput(_question);
        return _result.Task.WaitAsync(cancellationToken);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = GetComposerWidth(availableSize.Width);
        var height = Math.Max(0, availableSize.Height - 2 * Inset);
        _surface.Measure(new Size(width, height));
        return new Size(width, _surface.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var width = GetComposerWidth(finalSize.Width);
        var height = _surface.DesiredSize.Height;
        var rightLimit = Math.Max(Inset, finalSize.Width - Inset - width);
        var bottomLimit = Math.Max(Inset, finalSize.Height - Inset - height);
        var left = Math.Clamp(_selection.Center.X * finalSize.Width - width / 2, Inset, rightLimit);
        var below = _selection.Bottom * finalSize.Height + Gap;
        var above = _selection.Top * finalSize.Height - Gap - height;
        var top = below <= bottomLimit ? below :
            above >= Inset ? above :
            _selection.Top * finalSize.Height > (1 - _selection.Bottom) * finalSize.Height ? above : below;
        _surface.Arrange(new Rect(left, Math.Clamp(top, Inset, bottomLimit), width, height));
        return finalSize;
    }

    private static double GetComposerWidth(double previewWidth) =>
        Math.Clamp(previewWidth - 2 * Inset, 0, MaxComposerWidth);

    private void RebuildChips()
    {
        _chips.Children.Clear();
        foreach (var request in _requests)
        {
            var chip = MakeButton(new TextBlock { Text = request.Label, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 138 });
            chip.Height = 29;
            chip.Padding = new Thickness(10, 0);
            chip.CornerRadius = new CornerRadius(14.5);
            ToolTip.SetTip(chip, request.Question);
            chip.Click += (_, _) => _result.TrySetResult(request.Question);

            var edit = new MenuItem { Header = ModText.EditQuickRequestMenu(_isEnglish) };
            edit.Click += (_, _) => ShowRequestEditor(request);
            var remove = new MenuItem { Header = ModText.RemoveQuickRequestMenu(_isEnglish) };
            remove.Click += (_, _) =>
            {
                if (Save(_requests.Where(item => !ReferenceEquals(item, request)).ToArray())) ShowQuestion();
            };
            chip.ContextMenu = new ContextMenu { ItemsSource = new[] { edit, remove } };
            _chips.Children.Add(chip);
        }

        var add = IconButton(ModText.AddQuickRequestLabel(_isEnglish), "M4,10 L16,10 M10,4 L10,16");
        add.Width = 29;
        add.Height = 29;
        add.CornerRadius = new CornerRadius(14.5);
        add.Click += (_, _) => ShowRequestEditor(null);
        _chips.Children.Add(add);
    }

    private void ShowQuestion()
    {
        _notice.IsVisible = false;
        _body.Content = _inputRow;
        FocusInput(_question);
    }

    private void ShowRequestEditor(QuickRequest? existing)
    {
        _notice.IsVisible = false;
        var labelText = ModText.ChipLabelPlaceholder(_isEnglish);
        var questionText = ModText.QuickRequestContentPlaceholder(_isEnglish);
        var label = MakeInput(labelText, labelText);
        var question = MakeInput(questionText, questionText);
        label.Text = existing?.Label;
        question.Text = existing?.Question;
        label.MaxLength = 24;
        var save = MakeButton(ModText.SaveButton(_isEnglish), primary: true);
        save.IsDefault = true;
        save.IsEnabled = HasInputs();
        label.TextChanged += (_, _) => save.IsEnabled = HasInputs();
        question.TextChanged += (_, _) => save.IsEnabled = HasInputs();
        save.Click += (_, _) =>
        {
            var updated = new QuickRequest(label.Text!.Trim(), question.Text!.Trim());
            var requests = existing is null ? [.. _requests, updated] :
                _requests.Select(item => ReferenceEquals(item, existing) ? updated : item).ToArray();
            if (Save(requests)) ShowQuestion();
        };
        var back = MakeButton(ModText.BackButton(_isEnglish));
        back.Click += (_, _) => ShowQuestion();
        _body.Content = new StackPanel
        {
            Spacing = 7,
            Children =
            {
                label,
                question,
                new StackPanel
                {
                    Spacing = 6,
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Children = { back, save }
                }
            }
        };
        FocusInput(label);
        return;

        bool HasInputs() => !string.IsNullOrWhiteSpace(label.Text) && !string.IsNullOrWhiteSpace(question.Text);
    }

    private bool Save(QuickRequest[] requests)
    {
        if (!_store.TrySave(requests))
        {
            _notice.Text = ModText.SaveQuickRequestsFailed(_isEnglish);
            _notice.IsVisible = true;
            return false;
        }

        _requests = requests;
        RebuildChips();
        return true;
    }

    private static TextBox MakeInput(string placeholder, string label)
    {
        var input = new TextBox
        {
            PlaceholderText = placeholder,
            Background = Field,
            BorderBrush = Edge,
            Foreground = Text,
            CornerRadius = new CornerRadius(10),
            MinHeight = 36
        };
        AutomationProperties.SetName(input, label);
        return input;
    }

    private static void FocusInput(TextBox input)
    {
        if (!input.Focus())
            Dispatcher.UIThread.Post(() => input.Focus(), DispatcherPriority.Loaded);
    }

    private static Button MakeButton(object content, bool primary = false) => new()
    {
        Content = content,
        HorizontalContentAlignment = HorizontalAlignment.Center,
        VerticalContentAlignment = VerticalAlignment.Center,
        Background = primary ? Primary : Field,
        Foreground = primary ? PrimaryText : Text,
        BorderBrush = Edge,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(9),
        Padding = new Thickness(10, 4)
    };

    private static Button IconButton(string label, string path, bool primary = false)
    {
        var button = MakeButton(new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(path),
            Stroke = primary ? PrimaryText : Text,
            StrokeThickness = 1.6,
            StrokeLineCap = PenLineCap.Round,
            Stretch = Stretch.Uniform,
            Width = 15,
            Height = 15
        }, primary);
        button.Width = 36;
        button.Height = 36;
        button.Padding = new Thickness(0);
        AutomationProperties.SetName(button, label);
        ToolTip.SetTip(button, label);
        return button;
    }
}
