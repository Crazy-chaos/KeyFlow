<p align="center">
  <img src="assets/icon.png" width="112" height="112" alt="KeyFlow App Icon" />
</p>

<h1 align="center">KeyFlow —— Windows 开源免费连点器 · 鼠标宏 · 键盘宏流程工具</h1>

> **轻量、零依赖、绿色开源的 Windows 连点器（鼠标连点器 / 键盘连点器）、鼠标宏、键盘宏与可视化按键流程自动化工具**  
> A lightweight, zero-dependency, open-source Windows **Auto Clicker**, **Mouse Macro**, and **Keyboard Macro Workflow** tool built with native Win32 APIs and .NET Framework 4.8.

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows 10/11](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6.svg)](#)
[![Runtime: .NET Framework 4.8](https://img.shields.io/badge/Runtime-.NET%204.8%20Built--in-512BD4.svg)](#)
[![Build](https://github.com/Crazy-chaos/KeyFlow/actions/workflows/build.yml/badge.svg)](https://github.com/Crazy-chaos/KeyFlow/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Crazy-chaos/KeyFlow)](https://github.com/Crazy-chaos/KeyFlow/releases)

---

## 界面预览 (Screenshots)

### 1. 可视化虚拟键盘 & 键盘宏 / 流程按键编排
![KeyFlow 键盘宏与可视化虚拟键盘界面](docs/images/keyboard-macro.png)

### 2. 高精度鼠标连点器（支持单击/双击、固定坐标拾取、随机抖动、定时睡眠）
![KeyFlow 鼠标连点器界面](docs/images/mouse-clicker.png)

---

## 核心特性 (Features)

### 🖱 鼠标连点器（Auto Clicker）
- **全鼠标按键支持**：左键、右键、中键、侧键1（后退 X1）、侧键2（前进 X2），支持 **单击 / 双击**。
- **高精度毫秒级间隔**：支持 `5 ms` 起调，内置 `10ms / 25ms / 50ms / 100ms / 500ms / 1000ms` 一键速率预设与实时频率（`次/秒`）显示。
- **防吞点击与随机抖动**：支持自定义按键按下保持时长（推荐 3D 游戏设为 `20~50 ms`）与可选随机时间抖动（`±ms`）。
- **跟随光标 / 固定坐标点击**：支持随鼠标当前位置连点，或通过 **「3 秒后拾取鼠标坐标」** 锁定屏幕固定坐标。
- **次数上限与定时睡眠**：支持指定总点击次数、倒计时自动停止及结束后 **10 秒缓冲进入睡眠模式**。

### ⌨ 键盘宏、鼠标宏与流程编排（Keyboard & Mouse Macro Workflow）
- **完整 104 键可视化虚拟键盘**：自绘高 DPI 标准 ANSI 键盘面板（功能区、主键区、编辑方向区、小键盘区），鼠标点选即选中目标按键。
- **多键同时按（组合键宏）**：支持多选组合键（如 `LCtrl + C`、`LShift + 3`、`LAlt + Tab`），修饰键先下、松开逆序释放，内置防卡键追踪机制，强停绝不卡住 `Ctrl/Shift/Alt`。
- **自由流程按键与键鼠混合宏**：支持任意编排「按键/组合键」「鼠标左/右键点击」「精准毫秒延时（如按 `3` → 等 `30ms` → 按 `4`）」「按住 / 松开」，实时统计总流程耗时并强制校验每轮间隔大于总流程耗时，固定周期对齐不漂移。
- **一键按键宏录制**：通过标准 `WH_KEYBOARD_LL` 钩子录制真实键盘操作，自动过滤长按重复与快速连打误合并，智能识别组合键（如 `Ctrl + C`），支持保留真实延时或统一固定延时。
- **多方案管理与 JSON 分享**：内置多方案切换、复制、删除及 JSON 文件导入/导出。

### ⚙ 系统集成与开源友好
- **默认管理员权限启动**：内置标准 Windows UAC 清单（`requireAdministrator`），双击即提权运行，避免模拟输入被管理员权限窗口（UIPI）拦截；并可选通过 Windows 任务计划程序开启「开机管理员自启」。
- **自定义全局快捷键**：开始/暂停（默认 `F8`）、停止（默认 `F9`）、录制（默认 `F10`）均可点击输入框直接按键修改，带冲突检测，自动联动当前页签（键盘宏 / 鼠标连点器）。
- **定时停止与防睡眠管理**：运行期间自动防止系统意外休眠；支持定时停止并手动勾选「倒计时结束后电脑进入睡眠模式（10 秒缓冲可取消）」。
- **零外部依赖、单文件绿色版**：基于 Windows 10/11 原生内置 `.NET Framework 4.8`，体积约 ~280 KB（含多分辨率高清图标），无需安装任何运行库；克隆代码后双击 `build.bat` 即可秒级编译。

---

## 快速使用 (Quick Start)

1. 前往 [Releases](https://github.com/Crazy-chaos/KeyFlow/releases) 下载最新 `KeyFlow.exe`（或按下方指南本地一键编译）。
2. 双击 `KeyFlow.exe`，在系统 UAC 弹窗点击 **是** 以管理员权限运行。
3. **选择你需要的模式**：
   - **键盘宏 / 定时按键 / 组合键流程**：在「⌨ 键盘宏与流程编排」页签中，通过虚拟键盘点击选键或按 **`F10`** 录制宏；切回目标窗口后按 **`F8`** 开始/暂停、**`F9`** 停止。
   - **鼠标连点器**：切到「🖱 鼠标连点器」页签，选好按键与间隔（如左键 `100 ms`），切回目标窗口后同样按 **`F8`** 开始/暂停、**`F9`** 停止。
4. **修改快捷键**：点击顶部「开始/暂停」「停止」「录制」输入框直接按下新键，点击 **应用热键** 即可永久生效。

---

## 本地编译 (Build from Source)

无需安装 Visual Studio 或 .NET SDK，任意 Windows 10/11 电脑直接使用系统自带 `.NET Framework 4.x` 编译器即可构建并运行全部自动化自检：

```powershell
# PowerShell 一键编译并运行 10 项核心自检
.\build.ps1

# 或直接双击批处理脚本
build.bat
```

编译产物位于 `dist\KeyFlow.exe`。也可使用 Visual Studio / `dotnet build` 打开 `KeyFlow.csproj` 构建。

---

## 项目结构 (Project Structure)

```text
KeyFlow/
├── .github/workflows/build.yml      # GitHub Actions 自动编译与发布 Release 工作流
├── app.manifest                     # UAC requireAdministrator + Per-Monitor DPI 清单
├── build.ps1 / build.bat            # 零 SDK 依赖一键编译与自检脚本
├── KeyFlow.csproj                   # 标准 .NET Framework 4.8 项目文件
├── LICENSE                          # MIT 开源许可证
├── assets/                          # 应用图标（icon.png & 多分辨率 KeyFlow.ico）
├── docs/images/                     # 软件界面截图
└── src/
    ├── Program.cs                   # 入口、单实例锁与 10 项 --selftest 单元测试
    ├── Models/
    │   ├── KeyCodeInfo.cs           # 完整 104 键码表（VK / ScanCode / 扩展键）
    │   ├── MacroStep.cs             # 流程步骤模型（按键/组合键/鼠标点击/延时）
    │   ├── MouseConfig.cs           # 鼠标连点器配置模型
    │   └── AppConfig.cs             # 全局热键、方案、定时睡眠与配置模型
    ├── Core/
    │   ├── NativeInput.cs           # Win32 SendInput（键鼠扫描码/扩展键/光标定位）
    │   ├── HotkeyManager.cs         # 自定义全局热键注册与冲突检测
    │   ├── MacroRecorder.cs         # WH_KEYBOARD_LL 按键录制与组合键智能合并
    │   ├── MacroPlayer.cs           # 高精度周期对齐宏播放器 + 防卡键保护
    │   ├── MouseClickerEngine.cs    # 高精度鼠标连点器引擎 + 防卡键保护
    │   ├── PowerAndStartup.cs       # 防睡眠锁、休眠控制与任务计划管理员自启
    │   └── ConfigStore.cs           # 零依赖 JSON 配置与方案读写
    └── UI/
        ├── VirtualKeyboardControl.cs # 高 DPI 自绘 104 键可视化虚拟键盘
        ├── MouseClickerPanel.cs      # 鼠标连点器标签页界面
        ├── HotkeyCaptureBox.cs       # 点击即录制的快捷键输入框
        ├── Dialogs.cs                # 步骤编辑弹窗 & 10 秒睡眠确认缓冲窗
        └── MainForm.cs               # 主窗体
```

---

## 技术原理与免责声明 (Disclaimer)

- **纯标准公开 API**：本项目全部代码开源透明，仅调用 Windows 官方公开接口（`SendInput`、`MapVirtualKeyEx`、`RegisterHotKey`、`SetWindowsHookEx(WH_KEYBOARD_LL)`、`SetThreadExecutionState`、`SetSuspendState`、`timeBeginPeriod`），**不包含任何内存读写、进程注入或内核驱动级反作弊绕过**。
- **游戏兼容性提示**：键盘默认使用硬件扫描码（`KEYEVENTF_SCANCODE` + `KEYEVENTF_EXTENDEDKEY`），鼠标使用标准 `INPUT_MOUSE` 模拟；若特定网游反作弊系统主动屏蔽软件注入输入，软件层面不会也无法绕过。
- **合规使用**：本工具面向桌面效率自动化、重复点击/按键辅助、软件测试与个人学习。请遵守目标软件及游戏的用户协议，因违规使用导致的任何风险由使用者自行承担。

---

## 适用关键词 (Keywords)

`连点器` · `鼠标连点器` · `键盘连点器` · `鼠标宏` · `键盘宏` · `宏` · `按键宏` · `宏录制` · `按键录制` · `自动按键` · `定时按键` · `组合键宏` · `流程按键` · `开源连点器` · `Windows Auto Clicker` · `Mouse Macro` · `Keyboard Macro` · `Macro Recorder`

---

## License

Released under the [MIT License](LICENSE).
