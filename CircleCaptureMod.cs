using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Messaging;
using Everywhere.Automation;
using Everywhere.Chat;
using Everywhere.Configuration;
using Everywhere.Extensions;
using Everywhere.I18N;
using Everywhere.Interop;
using Everywhere.Messages;
using Everywhere.Modding.Abstractions;
using Everywhere.ProcessIsolation.Automation;
using Everywhere.Storage;
using Everywhere.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ShadUI;

namespace CircleCapture;

public sealed partial class CircleCaptureMod : IMod, IAsyncDisposable
{
    private static readonly KeyboardShortcut DefaultShortcut = new(Key.X,
        KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Shift);

    private IModContext _context = null!;
    private IShortcutListener _listener = null!;
    private ILogger _logger = null!;
    private IAsyncDisposable? _settings;
    private IDisposable? _shortcutRegistration;
    private KeyboardShortcut _shortcut;
    private SendPreferences _sendPreferences = new();
    private QuickRequestStore _quickRequests = null!;
    private Task? _capture;
    private MarkupWindow? _overlay;

    public ValueTask InitializeAsync(IModContext context, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context = context;
        _listener = context.Services.GetRequiredService<IShortcutListener>();
        _logger = context.Services.GetRequiredService<ILoggerFactory>().CreateLogger(context.ModId);
        _quickRequests = new QuickRequestStore(context.DataDirectory, _logger);
        _shortcut = ReadShortcut();
        _sendPreferences = ReadSendPreferences();
        _shortcutRegistration = Register(_shortcut);
        _settings = context.Services.GetRequiredService<IModSettingsRegistry>().Register(context, CreateSettings);
        return ValueTask.CompletedTask;
    }

    private string ShortcutPath => Path.Combine(_context.DataDirectory, "hotkey.txt");
    private string SendPreferencesPath => Path.Combine(_context.DataDirectory, "send.json");

    private SendPreferences ReadSendPreferences()
    {
        if (!File.Exists(SendPreferencesPath)) return new();
        try
        {
            var value = JsonSerializer.Deserialize(File.ReadAllText(SendPreferencesPath), CaptureSettingsJson.Default.SendPreferences);
            return value is null ? new() : value with
            {
                DelaySeconds = Math.Clamp(value.DelaySeconds, 0m, SendPreferences.MaxDelaySeconds),
                Language = SendPreferences.NormalizeLanguage(value.Language)
            };
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not read circle capture delivery settings.");
            return new();
        }
    }

    private bool TrySaveSendPreferences(SendPreferences preferences)
    {
        if (_sendPreferences == preferences) return true;
        try
        {
            Directory.CreateDirectory(_context.DataDirectory);
            File.WriteAllText(SendPreferencesPath, JsonSerializer.Serialize(preferences, CaptureSettingsJson.Default.SendPreferences));
            _sendPreferences = preferences;
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(ex, "Could not save circle capture delivery settings.");
            Warn(ModText.WarnSaveSendPreferencesFailed(IsEnglish()));
            return false;
        }
    }

    private bool IsEnglish() => ModText.ResolveIsEnglish(_sendPreferences.Language);

    private KeyboardShortcut ReadShortcut()
    {
        if (!File.Exists(ShortcutPath)) return DefaultShortcut;
        var value = File.ReadAllText(ShortcutPath);
        if (value.Length == 0) return default;
        try
        {
            var gesture = KeyGesture.Parse(value);
            return new KeyboardShortcut(gesture.Key, gesture.KeyModifiers);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            _logger.LogWarning(ex, "Could not read the saved circle capture shortcut.");
            return DefaultShortcut;
        }
    }

    private SettingsItems CreateSettings()
    {
        var en = IsEnglish();
        var updatingUi = false;

        var input = new KeyboardShortcutInputBox { Shortcut = _shortcut };
        input.PropertyChanged += (_, args) =>
        {
            if (args.Property != KeyboardShortcutInputBox.ShortcutProperty || input.Shortcut == _shortcut) return;
            var replacement = input.Shortcut;
            IDisposable? registration = null;
            try
            {
                registration = Register(replacement);
                Directory.CreateDirectory(_context.DataDirectory);
                File.WriteAllText(ShortcutPath, replacement.IsValid ? replacement.ToString() : string.Empty);
                _shortcutRegistration?.Dispose();
                _shortcutRegistration = registration;
                _shortcut = replacement;
            }
            catch (Exception ex)
            {
                registration?.Dispose();
                _logger.LogWarning(ex, "Could not change the circle capture shortcut.");
                input.Shortcut = _shortcut;
                Warn(ModText.WarnSaveShortcutFailed(IsEnglish()));
            }
        };

        var language = new ComboBox
        {
            ItemsSource = ModText.LanguageOptions(en),
            SelectedIndex = LanguageIndex(_sendPreferences.Language),
            MinWidth = 150
        };
        var mode = new ComboBox
        {
            ItemsSource = ModText.DeliveryModeOptions(en),
            SelectedIndex = _sendPreferences.AutomaticallySend ? 1 : 0,
            MinWidth = 150
        };
        var delay = new NumericUpDown
        {
            Minimum = 0,
            Maximum = SendPreferences.MaxDelaySeconds,
            Increment = 0.5m,
            FormatString = "0.##",
            Value = _sendPreferences.DelaySeconds,
            MinWidth = 120
        };
        var shortcutSetting = new SettingsControlItem(new SettingsControl<KeyboardShortcutInputBox>(input))
        {
            ControlDataContext = null,
            HeaderKey = new DirectLocaleKey(ModText.ShortcutHeader(en)),
            DescriptionKey = new DirectLocaleKey(ModText.ShortcutDescription(en))
        };
        var modeSetting = new SettingsControlItem(new SettingsControl<ComboBox>(mode))
        {
            ControlDataContext = null,
            HeaderKey = new DirectLocaleKey(ModText.DeliveryHeader(en)),
            DescriptionKey = new DirectLocaleKey(ModText.DeliveryDescription(en))
        };
        var delaySetting = new SettingsControlItem(new SettingsControl<NumericUpDown>(delay))
        {
            ControlDataContext = null,
            HeaderKey = new DirectLocaleKey(ModText.DelayHeader(en)),
            DescriptionKey = new DirectLocaleKey(ModText.DelayDescription(en)),
            IsVisible = _sendPreferences.AutomaticallySend
        };
        var languageSetting = new SettingsControlItem(new SettingsControl<ComboBox>(language))
        {
            ControlDataContext = null,
            HeaderKey = new DirectLocaleKey(ModText.LanguageHeader(en)),
            DescriptionKey = new DirectLocaleKey(ModText.LanguageDescription(en))
        };

        void RefreshSettingTexts()
        {
            var useEnglish = IsEnglish();
            updatingUi = true;
            try
            {
                var selectedMode = _sendPreferences.AutomaticallySend ? 1 : 0;
                var selectedLang = LanguageIndex(_sendPreferences.Language);
                language.ItemsSource = ModText.LanguageOptions(useEnglish);
                language.SelectedIndex = selectedLang;
                mode.ItemsSource = ModText.DeliveryModeOptions(useEnglish);
                mode.SelectedIndex = selectedMode;
                shortcutSetting.HeaderKey = new DirectLocaleKey(ModText.ShortcutHeader(useEnglish));
                shortcutSetting.DescriptionKey = new DirectLocaleKey(ModText.ShortcutDescription(useEnglish));
                modeSetting.HeaderKey = new DirectLocaleKey(ModText.DeliveryHeader(useEnglish));
                modeSetting.DescriptionKey = new DirectLocaleKey(ModText.DeliveryDescription(useEnglish));
                delaySetting.HeaderKey = new DirectLocaleKey(ModText.DelayHeader(useEnglish));
                delaySetting.DescriptionKey = new DirectLocaleKey(ModText.DelayDescription(useEnglish));
                languageSetting.HeaderKey = new DirectLocaleKey(ModText.LanguageHeader(useEnglish));
                languageSetting.DescriptionKey = new DirectLocaleKey(ModText.LanguageDescription(useEnglish));
            }
            finally
            {
                updatingUi = false;
            }
        }

        language.SelectionChanged += (_, _) =>
        {
            if (updatingUi || language.SelectedIndex < 0) return;
            var selected = language.SelectedIndex switch
            {
                1 => SendPreferences.ChineseLanguage,
                2 => SendPreferences.EnglishLanguage,
                _ => SendPreferences.AutoLanguage
            };
            if (!TrySaveSendPreferences(_sendPreferences with { Language = selected }))
            {
                updatingUi = true;
                language.SelectedIndex = LanguageIndex(_sendPreferences.Language);
                updatingUi = false;
                return;
            }
            RefreshSettingTexts();
        };
        mode.SelectionChanged += (_, _) =>
        {
            if (updatingUi || mode.SelectedIndex < 0) return;
            if (!TrySaveSendPreferences(_sendPreferences with { AutomaticallySend = mode.SelectedIndex == 1 }))
                mode.SelectedIndex = _sendPreferences.AutomaticallySend ? 1 : 0;
            delaySetting.IsVisible = _sendPreferences.AutomaticallySend;
        };
        delay.ValueChanged += (_, _) =>
        {
            if (delay.Value is { } seconds && !TrySaveSendPreferences(_sendPreferences with { DelaySeconds = seconds }))
                delay.Value = _sendPreferences.DelaySeconds;
        };
        return
        [
            shortcutSetting,
            modeSetting,
            delaySetting,
            languageSetting
        ];
    }

    private static int LanguageIndex(string? language) => SendPreferences.NormalizeLanguage(language) switch
    {
        SendPreferences.ChineseLanguage => 1,
        SendPreferences.EnglishLanguage => 2,
        _ => 0
    };

    private IDisposable? Register(KeyboardShortcut shortcut) =>
        shortcut.IsValid ? _listener.Register(shortcut, OnShortcut) : null;

    private void OnShortcut()
    {
        var window = GetForegroundWindow();
        Dispatcher.UIThread.Post(() =>
        {
            if (!_context.Stopping.IsCancellationRequested && _capture is not { IsCompleted: false })
                _capture = CaptureAsync(window, _context.Stopping);
        });
    }

    private async Task CaptureAsync(nint window, CancellationToken cancellationToken)
    {
        var en = IsEnglish();
        try
        {
            var chats = _context.Services.GetRequiredService<IChatContextManager>();
            var assistant = _context.Services.GetRequiredService<Settings>().Model.SelectedCustomAssistant;
            var destination = chats.Current;
            var preferences = _sendPreferences;
            en = ModText.ResolveIsEnglish(preferences.Language);
            if (assistant is null)
            {
                Warn(ModText.WarnSelectAssistant(en));
                return;
            }

            var visual = _context.Services.GetRequiredService<ChatVisualService>();
            var fields = VisualElementFields.Name | VisualElementFields.ProcessId;
            using var anchor = await visual.AcquireAnchorAsync(
                VisualElementLocator.FromNativeWindow(window), VisualElementResolution.TopLevel,
                new VisualElementQueryRequest(fields, 0), cancellationToken);
            if (anchor is null || anchor.Snapshot.ProcessId == Environment.ProcessId)
            {
                Warn(ModText.WarnFocusTargetWindow(en));
                return;
            }

            var snapshot = anchor.Snapshot;
            var capturedAt = DateTimeOffset.Now;
            using var frame = await anchor.Context.CaptureAnchorAsync(anchor, cancellationToken);
            using var preview = frame.ToAvaloniaBitmap() ?? throw new InvalidDataException("No screenshot pixels.");
            using var pixels = frame.ToSKImage() ?? throw new InvalidDataException("No screenshot pixels.");
            _overlay = new MarkupWindow(preview, frame.Bounds, en);
            var confirmed = await _overlay.PickAsync(pixels, preferences, _quickRequests, cancellationToken);
            if (confirmed is null) return;

            var annotation = confirmed.Image;
            using var png = new MemoryStream(annotation.Png, writable: false);
            var storage = _context.Services.GetRequiredService<IBlobStorage>();
            var blob = await storage.StorageBlobAsync(png, "image/png", cancellationToken: cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            var title = string.IsNullOrWhiteSpace(snapshot.Name) ? ModText.Unavailable(en) : snapshot.Name;
            var app = GetApplicationName(snapshot.ProcessId, en);
            var bounds = annotation.Selection;
            var description = ModText.AttachmentDescription(
                en, app, title, capturedAt, pixels.Width, pixels.Height,
                bounds.X, bounds.Y, bounds.Width, bounds.Height);
            var attachment = new FileAttachment(new DirectLocaleKey(ModText.AttachmentName(en)),
                blob.LocalPath, blob.Sha256, blob.MimeType, description);
            var question = string.IsNullOrWhiteSpace(confirmed.Question)
                ? ModText.DefaultQuestion(en)
                : confirmed.Question.Trim();
            var message = new UserChatMessage(question, [attachment]);
            var chatService = _context.Services.GetRequiredService<IChatService>();
            if (destination.Data.IsDisposed ||
                !await chatService.SubmitMessageAsync(destination, message, assistant, ChatInputDeliveryMode.Queue))
            {
                Warn(ModText.WarnSendFailed(en));
                return;
            }
            if (ReferenceEquals(chats.Current, destination))
                WeakReferenceMessenger.Default.Send(new CloakChatWindowMessage(false));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Circle capture failed.");
            if (!cancellationToken.IsCancellationRequested) Warn(ModText.WarnCaptureFailed(en));
        }
        finally
        {
            _overlay = null;
        }
    }

    private static string GetApplicationName(int? processId, bool en)
    {
        if (processId is not { } id) return ModText.Unavailable(en);
        try
        {
            using var process = Process.GetProcessById(id);
            return process.ProcessName;
        }
        catch (ArgumentException) { return ModText.Unavailable(en); }
        catch (InvalidOperationException) { return ModText.Unavailable(en); }
    }

    private static void Warn(string text)
    {
        ToastManager.ResolveHost(null)?.CreateToast(text).ShowWarning();
    }

    public async ValueTask DisposeAsync()
    {
        _shortcutRegistration?.Dispose();
        if (_context.StopReason != ModStopReason.Exit)
        {
            await Dispatcher.UIThread.InvokeAsync(() => _overlay?.Close());
            if (_capture is not null) await _capture.ConfigureAwait(false);
        }
        if (_settings is not null) await _settings.DisposeAsync();
    }

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();
}
