using Everywhere.I18N;

namespace CircleCapture;

internal static class ModText
{
    public static bool ResolveIsEnglish(string? language) => SendPreferences.NormalizeLanguage(language) switch
    {
        SendPreferences.ChineseLanguage => false,
        SendPreferences.EnglishLanguage => true,
        _ => !LocaleManager.CurrentLocale.ToCultureInfo().Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
    };

    public static string WindowTitle(bool en) => en ? "Circle Capture" : "圈选截图";
    public static string DrawHint(bool en) => en ? "Drag with left button to circle · Esc to cancel" : "按住左键圈选 · Esc 取消";
    public static string AutoSendCountdown(bool en, double seconds) => en
        ? $"Sending in {seconds:0.#}s · Esc to cancel"
        : $"将在 {seconds:0.#} 秒后自动发送 · Esc 取消";

    public static string AskPlaceholder(bool en) => en ? "Ask anything…" : "问点什么…";
    public static string AskAccessibleName(bool en) => en ? "Circle capture question" : "圈选截图问题";
    public static string SendLabel(bool en) => en ? "Send" : "发送";
    public static string CancelLabel(bool en) => en ? "Cancel capture" : "取消圈选";
    public static string AddQuickRequestLabel(bool en) => en ? "Add quick request" : "添加快捷请求";
    public static string EditQuickRequestMenu(bool en) => en ? "Edit quick request" : "编辑快捷请求";
    public static string RemoveQuickRequestMenu(bool en) => en ? "Remove quick request" : "移除快捷请求";
    public static string ChipLabelPlaceholder(bool en) => en ? "Chip label" : "气泡名称";
    public static string QuickRequestContentPlaceholder(bool en) => en ? "Quick request prompt" : "快捷请求内容";
    public static string SaveButton(bool en) => en ? "Save" : "保存";
    public static string BackButton(bool en) => en ? "Back" : "返回";
    public static string SaveQuickRequestsFailed(bool en) => en ? "Failed to save quick requests" : "快捷请求保存失败";

    public static string DefaultQuestion(bool en) => en
        ? "Please explain the content inside the white-bordered selection in the screenshot."
        : "请解读截图中白色边框选中的内容。";

    public static QuickRequest[] DefaultQuickRequests(bool en) => en
        ?
        [
            new QuickRequest("Explain", DefaultQuestion(true)),
            new QuickRequest("Fix issue", "Please analyze the issue shown in the selection and provide concrete steps to fix it."),
            new QuickRequest("Translate", "Please translate the text in the selection into English.")
        ]
        :
        [
            new QuickRequest("解读选区", DefaultQuestion(false)),
            new QuickRequest("修复问题", "请分析选区里显示的问题，并给出具体的修复步骤。"),
            new QuickRequest("文本翻译", "请将选区中的文字翻译成简体中文。")
        ];

    public static string[] LanguageOptions(bool en) => en
        ? ["Follow Everywhere", "简体中文", "English"]
        : ["跟随 Everywhere", "简体中文", "English"];

    public static string[] DeliveryModeOptions(bool en) => en
        ? ["Manual confirmation", "Auto-send"]
        : ["手动确认", "自动发送"];

    public static string ShortcutHeader(bool en) => en ? "Circle Capture Shortcut" : "圈选截图快捷键";
    public static string ShortcutDescription(bool en) => en ? "Clear the shortcut to disable circle capture." : "清除快捷键可关闭圈选。";
    public static string DeliveryHeader(bool en) => en ? "After Circling" : "圈选后发送方式";
    public static string DeliveryDescription(bool en) => en
        ? "Manual confirmation lets you ask a question or click a quick request; auto-send asks the assistant to explain the selection."
        : "手动确认可填写问题或点击快捷气泡；自动发送请助手解读圈选内容。";
    public static string DelayHeader(bool en) => en ? "Auto-Send Delay (Seconds)" : "自动发送等待时间（秒）";
    public static string DelayDescription(bool en) => en
        ? "Time between showing the framed selection and starting the exit animation."
        : "从选区显示到退出动画开始的时间。";
    public static string LanguageHeader(bool en) => en ? "Language" : "语言 / Language";
    public static string LanguageDescription(bool en) => en
        ? "Choose the display language for Circle Capture settings, overlay, and default prompts."
        : "选择圈选截图设置、浮层界面与默认提示词的显示语言。";

    public static string WarnSaveSendPreferencesFailed(bool en) => en ? "Could not save circle capture settings" : "无法保存圈选发送设置";
    public static string WarnSaveShortcutFailed(bool en) => en ? "Could not save circle capture shortcut" : "无法保存圈选快捷键";
    public static string WarnSelectAssistant(bool en) => en ? "Please select an assistant in Everywhere first" : "请先在 Everywhere 选择助手";
    public static string WarnFocusTargetWindow(bool en) => en ? "Press the shortcut while focused on the window you want to capture" : "请在要截图的应用窗口中按下快捷键";
    public static string WarnSendFailed(bool en) => en ? "Failed to send screenshot to the original chat" : "未能将截图发送到原会话";
    public static string WarnCaptureFailed(bool en) => en ? "Circle capture failed" : "圈选截图失败";

    public static string Unavailable(bool en) => en ? "Unavailable" : "未提供";
    public static string AttachmentName(bool en) => en ? "Circle Capture" : "圈选截图";

    public static string AttachmentDescription(
        bool en,
        string app,
        string title,
        DateTimeOffset capturedAt,
        int imageWidth,
        int imageHeight,
        int x,
        int y,
        int width,
        int height) => en
        ? $"The white glowing frame marks the region circled by the user; the dimmed area outside preserves surrounding context. "
          + $"App: {app}; Window: {title}; Captured at: {capturedAt:O}; Image: {imageWidth} × {imageHeight} px; "
          + $"Selection rectangle (from top-left, px): x={x}, y={y}, width={width}, height={height}."
        : $"白色发光边框内是用户圈选的区域，框外保留了压暗的上下文。应用：{app}；窗口：{title}；"
          + $"截图时间：{capturedAt:O}；图像：{imageWidth} × {imageHeight} px；"
          + $"选区矩形（距图像左上角，px）：x={x}, y={y}, 宽={width}, 高={height}。";
}
