# Circle Capture for Everywhere

English | [简体中文](README.zh-Hans.md)

**Circle Capture** (`atlasfish.circle-capture`) is a friendlier screen-perception entry Mod for [Everywhere](https://github.com/Sylinko/Everywhere) (Windows). Press a global shortcut, freely circle anything on your active window, and send the highlighted screenshot with one-click quick requests or a custom prompt directly to your assistant.

## Preview

### 1. Freehand Circle Selection
Press `Ctrl+Alt+Shift+X` on any application window to freeze the current view and draw freely around what you want to ask about.

![Freehand circle selection](https://raw.githubusercontent.com/atlasfish/circle-capture-for-everywhere/main/docs/circle-drawing.png)

### 2. Glowing Frame & Floating Quick-Request Composer
Release the mouse button to convert the stroke into a crisp white glowing frame while keeping the surrounding area subtly dimmed for context. A translucent composer floats right next to your selection with one-click quick requests and a question box.

![Framed selection and floating composer](https://raw.githubusercontent.com/atlasfish/circle-capture-for-everywhere/main/docs/selection-composer.png)

### 3. Submitted Directly to Your Assistant
After clicking a quick-request chip or pressing Enter, the overlay smoothly shrinks away and submits the framed screenshot + prompt + window metadata to your active Everywhere conversation.

![Submitted screenshot and assistant response](https://raw.githubusercontent.com/atlasfish/circle-capture-for-everywhere/main/docs/chat-result.png)

## Features

- **Friendlier screen-perception entry**: No rectangular crop juggling or manual file attachments—just circle what caught your eye and ask.
- **Selection-relative translucent composer**: Appears near your selection (preferring below, falling back above) and stays inside the window bounds.
- **Multiple displays**: The preview stays over the captured window on its own display, including displays with different scaling. If the window spans displays, the full preview fits on the display with the largest overlap.
- **One-click customizable quick requests**: Defaults to **Explain**, **Fix issue**, and **Translate** (click a chip to send immediately). Click **+** to add your own, or right-click any chip to edit or remove it.
- **Manual or auto-send delivery**: Choose between manual confirmation (default) or auto-send with a configurable `0–60` second delay before the smooth shrink-and-fade exit animation.
- **Bilingual UI (`Language` setting)**: Follow Everywhere's display language automatically, or switch explicitly between **English** and **简体中文**.
- **Non-intrusive chat submission**: Submits a standalone message to the active conversation and assistant (queuing automatically if busy) without touching your unsent draft.

## Requirements

- **OS**: Windows 10 / 11
- **Host**: Everywhere `1.0` (`>= 1.0.0-canary.20261208.36`, `< 1.1.0`)

## Installation

### From the Official Mod Registry
1. Open Everywhere and go to **Mods → Discover**.
2. Search for **Circle Capture** (`atlasfish.circle-capture`) and click **Install**.

### Manual Local Import
1. Download `atlasfish.circle-capture-<version>.zip` from [GitHub Releases](https://github.com/atlasfish/circle-capture-for-everywhere/releases).
2. In Everywhere, open **Mods → Import Local Mod** and select the downloaded `.zip` archive.

## Usage & Settings

- **Default shortcut**: `Ctrl+Alt+Shift+X` (press while focused on the target application window).
- **Cancel**: Press `Esc`, right-click on the screenshot background, or click the cancel button in the floating composer.
- **Mod Settings** (available on the Mod detail page in Everywhere):
  - **Circle Capture Shortcut**: Rebind or clear to disable.
  - **After Circling**: `Manual confirmation` (default) or `Auto-send`.
  - **Auto-Send Delay (Seconds)**: `0–60` seconds (default `1` second; visible in auto-send mode).
  - **Language**: `Follow Everywhere` (default), `简体中文`, or `English`.

## Privacy & Screen Access Disclosure

- **Full visible window capture**: When triggered, Circle Capture captures the **entire visible active application window**, marks the circled region with a white glowing border, and dims the area outside the selection so the assistant retains surrounding context. **Content outside the white frame remains visible in the sent PNG** (it is not cropped out).
- **Attached metadata**: Each capture includes the application process name, window title (when available), capture timestamp, image pixel dimensions, and the selection rectangle coordinates.
- **Local-only storage & no telemetry**: Circle Capture makes no external network requests and collects no telemetry. All preferences (`hotkey.txt`, `send.json`, `quick-requests.json`) are stored locally in the Mod's assigned `DataDirectory`.

## License

Licensed under the [MIT License](LICENSE).

> **Disclaimer**: Circle Capture is an independent third-party Mod for Everywhere and is not affiliated with or endorsed by Sylinko Inc.
