using System;
using System.Runtime.InteropServices;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public static class NativeInput
    {
        public const uint INPUT_MOUSE = 0;
        public const uint INPUT_KEYBOARD = 1;
        public const uint KEYEVENTF_EXTENDEDKEY = 0x0001;
        public const uint KEYEVENTF_KEYUP = 0x0002;
        public const uint KEYEVENTF_SCANCODE = 0x0008;

        public const uint MOUSEEVENTF_MOVE = 0x0001;
        public const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        public const uint MOUSEEVENTF_LEFTUP = 0x0004;
        public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        public const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        public const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        public const uint MOUSEEVENTF_XDOWN = 0x0080;
        public const uint MOUSEEVENTF_XUP = 0x0100;
        public const uint MOUSEEVENTF_WHEEL = 0x0800;
        public const uint XBUTTON1 = 0x0001;
        public const uint XBUTTON2 = 0x0002;

        public const uint MAPVK_VK_TO_VSC = 0x00;
        public const uint MAPVK_VK_TO_VSC_EX = 0x04;

        public const int WM_HOTKEY = 0x0312;
        public const uint MOD_ALT = 0x0001;
        public const uint MOD_CONTROL = 0x0002;
        public const uint MOD_SHIFT = 0x0004;
        public const uint MOD_WIN = 0x0008;
        public const uint MOD_NOREPEAT = 0x4000;

        public const int WH_KEYBOARD_LL = 13;
        public const int WH_MOUSE_LL = 14;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_KEYUP = 0x0101;
        public const int WM_SYSKEYDOWN = 0x0104;
        public const int WM_SYSKEYUP = 0x0105;
        public const uint LLKHF_INJECTED = 0x00000010;

        public const int WM_MOUSEMOVE = 0x0200;
        public const int WM_LBUTTONDOWN = 0x0201;
        public const int WM_LBUTTONUP = 0x0202;
        public const int WM_RBUTTONDOWN = 0x0204;
        public const int WM_RBUTTONUP = 0x0205;
        public const int WM_MBUTTONDOWN = 0x0207;
        public const int WM_MBUTTONUP = 0x0208;
        public const int WM_MOUSEWHEEL = 0x020A;
        public const int WM_XBUTTONDOWN = 0x020B;
        public const int WM_XBUTTONUP = 0x020C;
        public const uint LLMHF_INJECTED = 0x00000001;

        public const uint ES_CONTINUOUS = 0x80000000;
        public const uint ES_SYSTEM_REQUIRED = 0x00000001;

        public delegate IntPtr LowLevelHookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int x;
            public int y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        public struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", SetLastError = true)]
        public static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        public static extern uint MapVirtualKeyEx(uint uCode, uint uMapType, IntPtr dwhkl);

        [DllImport("user32.dll")]
        public static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelHookProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll")]
        public static extern uint SetThreadExecutionState(uint esFlags);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("winmm.dll")]
        public static extern uint timeBeginPeriod(uint uPeriod);

        [DllImport("winmm.dll")]
        public static extern uint timeEndPeriod(uint uPeriod);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetCursorPos(int X, int Y);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool GetCursorPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern IntPtr WindowFromPoint(POINT point);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        public static ushort ResolveScanCode(ushort vk, out bool isExtended)
        {
            ushort norm = KeyCatalog.NormalizeVk(vk);
            var info = KeyCatalog.GetByVk(norm);
            isExtended = info != null && info.IsExtended;

            IntPtr hkl = GetKeyboardLayout(0);
            uint mappedEx = MapVirtualKeyEx(norm, MAPVK_VK_TO_VSC_EX, hkl);
            if (mappedEx != 0)
            {
                if ((mappedEx & 0xFF00) == 0xE000 || (mappedEx & 0xFF00) == 0xE100)
                {
                    isExtended = true;
                }
                return (ushort)(mappedEx & 0xFF);
            }

            uint mapped = MapVirtualKeyEx(norm, MAPVK_VK_TO_VSC, hkl);
            if (mapped != 0)
            {
                return (ushort)(mapped & 0xFF);
            }

            if (info != null)
            {
                return info.DefaultScanCode;
            }
            return 0;
        }

        public static INPUT BuildKeyboardInput(ushort vk, bool keyUp, bool useScanCode)
        {
            ushort norm = KeyCatalog.NormalizeVk(vk);
            bool isExtended;
            ushort scan = ResolveScanCode(norm, out isExtended);

            uint flags = 0;
            bool actualScan = useScanCode && scan != 0;
            if (actualScan)
            {
                flags |= KEYEVENTF_SCANCODE;
            }
            if (isExtended)
            {
                flags |= KEYEVENTF_EXTENDEDKEY;
            }
            if (keyUp)
            {
                flags |= KEYEVENTF_KEYUP;
            }

            var input = new INPUT();
            input.type = INPUT_KEYBOARD;
            input.U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wVk = actualScan ? (ushort)0 : norm,
                    wScan = scan,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            };
            return input;
        }

        public static uint SendKey(ushort vk, bool keyUp, bool useScanCode)
        {
            INPUT input = BuildKeyboardInput(vk, keyUp, useScanCode);
            return SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        public static INPUT BuildMouseInput(string button, bool isUp)
        {
            uint flags;
            uint mouseData = 0;

            if (button == MouseButtonKind.Right)
            {
                flags = isUp ? MOUSEEVENTF_RIGHTUP : MOUSEEVENTF_RIGHTDOWN;
            }
            else if (button == MouseButtonKind.Middle)
            {
                flags = isUp ? MOUSEEVENTF_MIDDLEUP : MOUSEEVENTF_MIDDLEDOWN;
            }
            else if (button == MouseButtonKind.X1)
            {
                flags = isUp ? MOUSEEVENTF_XUP : MOUSEEVENTF_XDOWN;
                mouseData = XBUTTON1;
            }
            else if (button == MouseButtonKind.X2)
            {
                flags = isUp ? MOUSEEVENTF_XUP : MOUSEEVENTF_XDOWN;
                mouseData = XBUTTON2;
            }
            else
            {
                flags = isUp ? MOUSEEVENTF_LEFTUP : MOUSEEVENTF_LEFTDOWN;
            }

            var input = new INPUT();
            input.type = INPUT_MOUSE;
            input.U = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    dx = 0,
                    dy = 0,
                    mouseData = mouseData,
                    dwFlags = flags,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            };
            return input;
        }

        public static INPUT BuildMouseMoveRelativeInput(int dx, int dy)
        {
            var input = new INPUT();
            input.type = INPUT_MOUSE;
            input.U = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    dx = dx,
                    dy = dy,
                    mouseData = 0,
                    dwFlags = MOUSEEVENTF_MOVE,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            };
            return input;
        }

        public static INPUT BuildMouseWheelInput(int wheelDelta)
        {
            var input = new INPUT();
            input.type = INPUT_MOUSE;
            input.U = new InputUnion
            {
                mi = new MOUSEINPUT
                {
                    dx = 0,
                    dy = 0,
                    mouseData = unchecked((uint)wheelDelta),
                    dwFlags = MOUSEEVENTF_WHEEL,
                    time = 0,
                    dwExtraInfo = IntPtr.Zero
                }
            };
            return input;
        }

        public static uint SendMouseButton(string button, bool isUp)
        {
            INPUT input = BuildMouseInput(button, isUp);
            return SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        public static uint SendMouseMoveRelative(int dx, int dy)
        {
            if (dx == 0 && dy == 0) return 0;
            INPUT input = BuildMouseMoveRelativeInput(dx, dy);
            return SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        public static uint SendMouseWheel(int wheelDelta)
        {
            if (wheelDelta == 0) return 0;
            INPUT input = BuildMouseWheelInput(wheelDelta);
            return SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
        }

        public static bool IsPointOnCurrentProcessWindow(POINT pt, uint currentPid)
        {
            IntPtr h = WindowFromPoint(pt);
            if (h == IntPtr.Zero) return false;
            uint pid;
            GetWindowThreadProcessId(h, out pid);
            return pid == currentPid;
        }
    }
}
