<p align="center">
  <img src="assets/icon.png" width="112" height="112" alt="KeyFlow App Icon" />
</p>

<h1 align="center">KeyFlow —— Windows 开源免费连点器 · 鼠标宏 · 键盘宏流程工具</h1>

> **轻量、零依赖、绿色开源的 Windows 连点器（鼠标连点器 / 键盘连点器）、鼠标宏、键盘宏与可视化键鼠混合流程自动化工具**  
> A lightweight, zero-dependency, open-source Windows **Auto Clicker**, **Mouse Macro**, and **Unified Keyboard + Mouse Macro Workflow** tool built with native Win32 APIs and .NET Framework 4.8.

[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![Platform: Windows 10/11](https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-0078D6.svg)](#)
[![Runtime: .NET Framework 4.8](https://img.shields.io/badge/Runtime-.NET%204.8%20Built--in-512BD4.svg)](#)
[![Build](https://github.com/Crazy-chaos/KeyFlow/actions/workflows/build.yml/badge.svg)](https://github.com/Crazy-chaos/KeyFlow/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/v/release/Crazy-chaos/KeyFlow)](https://github.com/Crazy-chaos/KeyFlow/releases)

---

## 界面预览 (Screenshot)

### 统一单页键鼠宏与连点器工作台（v1.1.0）
![KeyFlow 统一键鼠宏、可视化虚拟键盘与鼠标连点器界面](docs/images/keyflow-main.png)

---

## 核心特性 (Features)

### 🖱 鼠标连点、鼠标移动距离与键鼠融合（Unified Mouse + Keyboard）
- **连点器与宏彻底合并**：同一套工作台与流程引擎，既可一键跑纯鼠标连点（内置 `鼠标左键连点 (每100ms)` 预设与 `50ms / 100ms / 500ms / 1秒 / 20秒` 快捷频率），也可自由编排 **键盘 + 鼠标点击 + 鼠标移动 + 滚轮 + 延时** 的混合动作流程。
- **全鼠标动作支持**：支持左键、右键、中键、侧键1（X1）、侧键2（X2）的 **单击 / 双击 / 按住 / 松开**，以及 **滚轮向上/向下**。
- **支持鼠标相对移动距离（`ΔX, ΔY`）与固定坐标（`X, Y`）**：
  - **相对移动距离**：通过标准 Win32 `SendInput`（`MOUSEEVENTF_MOVE`）发送精准像素位移（如 `ΔX:+80, ΔY:-30`），支持瞬移或分步平滑移动（自定义移动耗时 `ms`），累积整数误差归零。
  - **固定屏幕坐标**：支持手动输入或 **「◎ 3秒拾取」** 自动锁定屏幕坐标，底部实时监控光标 `(X, Y)`。
- **随机防规律抖动**：支持每轮间隔随机抖动（`±ms`），同时保证总耗时校验合规。

### ⌨ 可视化全键盘与精准流程编排（Keyboard Macro Workflow）
- **完整 104 键可视化虚拟键盘**：自绘高 DPI 标准 ANSI 键盘面板（功能区、主键区、编辑方向区、小键盘区），鼠标点选即选中目标按键。
- **多键同时按（组合键宏）**：支持多选组合键（如 `LCtrl + C`、`LShift + 3`、`LAlt + Tab`），修饰键先下、松开逆序释放；内置键鼠双重防卡键追踪机制，强停绝不卡住键盘或鼠标键。
- **总流程耗时校验与周期对齐**：实时统计全部步骤总耗时，强制校验 `每轮间隔 > 总流程耗时`（不足时可一键自动调大），并以固定周期对齐触发防止时间漂移。
- **多方案管理与 JSON 分享**：内置多方案切换、复制、删除与 JSON 文件导入/导出。

### ● 统一键鼠录制（可手动勾选鼠标是否参与）
- **自由勾选录制内容**：录制区提供独立复选框——**`录制键盘`**、**`录制鼠标点击`**、**`录制鼠标移动`**，完全按需手动控制是否让鼠标参与录制。
- **鼠标移动距离智能合并**：开启「录制鼠标移动」后，可选记录 **相对移动距离 (`ΔX, ΔY`)** 或 **固定屏幕坐标 (`X, Y`)**，支持设置最小移动像素阈值（默认 `15 px`）自动过滤手抖杂点并合并连续移动。
- **智能过滤干扰**：通过标准 `WH_KEYBOARD_LL` + `WH_MOUSE_LL` 钩子录制，自动忽略点击 KeyFlow 自身窗口（如点「停止录制」按钮）、自动过滤长按重复事件并智能合并修饰组合键（如 `Ctrl + C`），快速连打（如 `1 → 2 → 3`）保持独立顺序步骤。

### ⚙ 系统集成与定时睡眠
- **默认管理员权限启动**：内置标准 Windows UAC 清单（`requireAdministrator`），双击即提权运行，避免模拟输入被管理员权限窗口（UIPI）拦截；并可选通过 Windows 任务计划程序开启「开机管理员自启」。
- **自定义全局快捷键**：开始/暂停（默认 `F8`）、停止（默认 `F9`）、录制（默认 `F10`）均可点击输入框直接按键修改，带冲突检测与自动持久化。
- **定时停止与睡眠模式**：运行期间自动防止系统意外休眠；支持定时停止并手动勾选「倒计时结束后电脑进入睡眠模式（10 秒缓冲可取消）」。
- **零外部依赖、单文件绿色版**：基于 Windows 10/11 原生内置 `.NET Framework 4.8`，体积约 ~285 KB（含多分辨率高清图标），无需安装任何运行库；克隆代码后双击 `build.bat` 即可秒级编译。

---

## 快速使用 (Quick Start)

1. 前往 [Releases](https://github.com/Crazy-chaos/KeyFlow/releases) 下载最新 `KeyFlow.exe`（或按下方指南本地一键编译）。
2. 双击 `KeyFlow.exe`，在系统 UAC 弹窗点击 **是** 以管理员权限运行。
3. **开箱即用预设方案**（顶部「当前方案」一键切换）：
   - `默认挂机 (每20秒按3)`：每 20 秒自动按一次数字键 `3`。
   - `鼠标左键连点 (每100ms)`：每秒 10 次左键连点，可在右侧一键切 `50ms / 100ms / 500ms` 等频率。
   - `键鼠混合流程 (按3→移鼠→左键)`：演示键盘按键 + 延时 + 相对移动距离 + 鼠标左键的完整流程。
4. **录制自己的键鼠宏**：勾选底部需要的录制项（键盘 / 鼠标点击 / 鼠标移动及距离模式），按 **`F10`** 开始录制，操作完成后再按 **`F10`** 结束；切回目标窗口按 **`F8`** 开始/暂停、**`F9`** 停止。

---

## 本地编译 (Build from Source)

无需安装 Visual Studio 或 .NET SDK，任意 Windows 10/11 电脑直接使用系统自带 `.NET Framework 4.x` 编译器即可构建并运行全部 13 项自动化自检：

```powershell
# PowerShell 一键编译并运行 13 项核心自检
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
    ├── Program.cs                   # 入口、单实例锁与 13 项 --selftest 单元测试
    ├── Models/
    │   ├── KeyCodeInfo.cs           # 完整 104 键码表（VK / ScanCode / 扩展键）
    │   ├── MacroStep.cs             # 统一键鼠流程步骤模型（按键/组合键/点击/移动距离/滚轮/延时）
    │   ├── MouseConfig.cs           # 鼠标按键与定位模式定义
    │   └── AppConfig.cs             # 全局热键、方案、录制选项、定时睡眠与配置模型
    ├── Core/
    │   ├── NativeInput.cs           # Win32 SendInput（键鼠扫描码/相对移动/滚轮/光标与窗口检测）
    │   ├── HotkeyManager.cs         # 自定义全局热键注册与冲突检测
    │   ├── MacroRecorder.cs         # WH_KEYBOARD_LL + WH_MOUSE_LL 联合键鼠录制与距离合并
    │   ├── MacroPlayer.cs           # 高精度周期对齐统一播放器 + 键鼠双重防卡键保护
    │   ├── PowerAndStartup.cs       # 防睡眠锁、休眠控制与任务计划管理员自启
    │   └── ConfigStore.cs           # 零依赖 JSON 配置与方案读写
    └── UI/
        ├── VirtualKeyboardControl.cs # 高 DPI 自绘 104 键可视化虚拟键盘
        ├── HotkeyCaptureBox.cs       # 点击即录制的快捷键输入框
        ├── Dialogs.cs                # 全功能步骤编辑器（含鼠标移动距离）& 10 秒睡眠确认窗
        └── MainForm.cs               # 统一键鼠宏与连点器主窗体
```

---

## 技术原理与免责声明 (Disclaimer)

- **纯标准公开 API**：本项目全部代码开源透明，仅调用 Windows 官方公开接口（`SendInput`、`MapVirtualKeyEx`、`RegisterHotKey`、`SetWindowsHookEx(WH_KEYBOARD_LL / WH_MOUSE_LL)`、`SetThreadExecutionState`、`SetSuspendState`、`timeBeginPeriod`），**不包含任何内存读写、进程注入或内核驱动级反作弊绕过**。
- **游戏兼容性提示**：键盘默认使用硬件扫描码（`KEYEVENTF_SCANCODE` + `KEYEVENTF_EXTENDEDKEY`），鼠标点击/相对移动/滚轮使用标准 `INPUT_MOUSE` 模拟；若特定网游反作弊系统主动屏蔽软件注入输入，软件层面不会也无法绕过。
- **合规使用**：本工具面向桌面效率自动化、重复点击/按键辅助、软件测试与个人学习。请遵守目标软件及游戏的用户协议，因违规使用导致的任何风险由使用者自行承担。

---

## 适用关键词 (Keywords)

`连点器` · `鼠标连点器` · `键盘连点器` · `鼠标宏` · `键盘宏` · `键鼠宏` · `宏` · `按键宏` · `宏录制` · `鼠标录制` · `鼠标移动宏` · `自动按键` · `定时按键` · `组合键宏` · `流程按键` · `开源连点器` · `Windows Auto Clicker` · `Mouse Macro` · `Keyboard Macro` · `Macro Recorder`

---

## License

Released under the [MIT License](LICENSE).
