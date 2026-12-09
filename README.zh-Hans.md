# 圈选截图（Circle Capture for Everywhere）

[English](README.md) | 简体中文

**圈选截图**（`atlasfish.circle-capture`）是一款面向 [Everywhere](https://github.com/Sylinko/Everywhere)（Windows）的**更友好的屏幕感知入口 Mod**。按下全局快捷键即可在当前活动窗口上自由画圈，松手后自动生成高亮选区，并通过一键快捷气泡或自定义提问直接发送给助手。

## 效果预览

### 1. 自由画圈选取
在任意应用窗口按下 `Ctrl+Alt+Shift+X`，冻结当前画面并用半透明亮色笔迹自由圈选需要关注的内容。

![自由画圈选取](https://raw.githubusercontent.com/atlasfish/circle-capture-for-everywhere/main/docs/circle-drawing.png)

### 2. 发光外框与悬浮快捷提问面板
松手后，轨迹自动转换为白色发光外切矩形，框内保持原始亮度，框外适度压暗以保留上下文。选区附近自动浮现半透明输入面板，支持一键点击快捷气泡直接发送，或输入自定义问题。

![选区高亮与悬浮快捷面板](https://raw.githubusercontent.com/atlasfish/circle-capture-for-everywhere/main/docs/selection-composer.png)

### 3. 自动发送到助手并获得解答
点击快捷气泡或发送自定义问题后，画面平滑缩小淡出，自动将带高亮选区的整窗截图、提问内容与窗口元信息提交给当前 Everywhere 会话与助手。

![发送给助手后的对话界面](https://raw.githubusercontent.com/atlasfish/circle-capture-for-everywhere/main/docs/chat-result.png)

## 核心特性

- **更友好的屏幕感知入口**：无需繁琐的矩形框选或手动粘贴截图，像手机“圈选即搜”一样，圈一下就能问助手。
- **跟随选区的半透明面板**：自动定位在选区附近（优先下方，空间不足时放到上方），始终保持在窗口范围内。
- **多屏幕支持**：预览跟随目标窗口所在的显示器，并按该屏幕的缩放比例显示。窗口横跨多个屏幕时，完整预览等比放在重叠面积最大的屏幕上。
- **可自定义一键快捷气泡**：默认内置 **解读选区 / 修复问题 / 文本翻译**（点击即刻发送）；点击 **+** 添加自定义快捷请求，右键任意气泡可编辑或删除。
- **手动确认与自动发送双模式**：默认手动确认；也可在设置中切换为自动发送，并自定义 `0–60` 秒等待时间，发送前播放平滑缩小淡出动画。
- **中英文双语适配**：设置中提供语言选项，支持 **跟随 Everywhere**、**简体中文** 与 **English**。
- **独立提交不打扰草稿**：向快捷键触发时的会话与助手发送独立消息（忙碌时自动排队），不影响聊天框里尚未发送的草稿。

## 运行环境

- **系统**：Windows 10 / 11
- **宿主**：Everywhere `1.0`（`>= 1.0.0-canary.20261208.36`，`< 1.1.0`）

## 安装方式

### 通过官方 Mod 源安装
1. 打开 Everywhere，进入 **模组 → 发现**。
2. 搜索 **圈选截图**（`atlasfish.circle-capture`）并点击安装。

### 本地手动导入
1. 从 [GitHub Releases](https://github.com/atlasfish/circle-capture-for-everywhere/releases) 下载 `atlasfish.circle-capture-<版本>.zip`。
2. 在 Everywhere 中进入 **模组 → 本地导入**，选择下载的 `.zip` 安装包。

## 使用与设置

- **默认快捷键**：`Ctrl+Alt+Shift+X`（在目标应用窗口激活时按下）。
- **取消操作**：按 `Esc`、右键点击截图背景区域，或点击悬浮面板的取消按钮。
- **模组设置**（在 Everywhere 模组详情页中配置）：
  - **圈选截图快捷键**：自定义快捷键，清除即可停用。
  - **圈选后发送方式**：`手动确认`（默认）或 `自动发送`。
  - **自动发送等待时间（秒）**：`0–60` 秒（默认 `1` 秒，仅自动发送模式下显示）。
  - **语言 / Language**：`跟随 Everywhere`（默认）、`简体中文` 或 `English`。

## 隐私与屏幕访问说明

- **整窗可见画面发送**：触发快捷键时，本 Mod 捕获当前前台应用窗口的**完整可见画面**，用白色发光边框标出选区，并将框外区域压暗以保留上下文。**选区外部的窗口内容在发送的 PNG 中仍然可见**，并非仅裁剪框内图像。
- **附带元信息**：每次发送的附件描述包含应用进程名、窗口标题（可获取时）、截图时间、图像像素尺寸及选区矩形坐标。
- **纯本地存储、无遥测**：本 Mod 不发起任何外部网络请求，也不收集遥测数据。所有设置（`hotkey.txt`、`send.json`、`quick-requests.json`）仅保存在模组本地的 `DataDirectory` 中。

## 许可证

本项目采用 [MIT License](LICENSE) 开源。

> **声明**：本模组为面向 Everywhere 的独立第三方模组，与 Sylinko Inc. 无官方关联或背书关系。
