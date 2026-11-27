using System;
using System.Collections.Generic;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public enum HotkeyAction
    {
        ToggleRun = 1001,
        StopRun = 1002,
        ToggleRecord = 1003
    }

    public sealed class HotkeyManager : IDisposable
    {
        private IntPtr _hwnd;
        private readonly Dictionary<HotkeyAction, HotkeyBinding> _active = new Dictionary<HotkeyAction, HotkeyBinding>();

        public void Attach(IntPtr hwnd)
        {
            _hwnd = hwnd;
        }

        public bool ApplyAll(HotkeyBinding toggle, HotkeyBinding stop, HotkeyBinding record, out string errorMessage)
        {
            errorMessage = string.Empty;

            if (toggle == null || stop == null || record == null || toggle.Vk == 0 || stop.Vk == 0 || record.Vk == 0)
            {
                errorMessage = "所有快捷键均不能为空。";
                return false;
            }

            if (toggle.Matches(stop) || toggle.Matches(record) || stop.Matches(record))
            {
                errorMessage = "开始/暂停、停止、录制三个快捷键不能重复。";
                return false;
            }

            var backup = new Dictionary<HotkeyAction, HotkeyBinding>();
            foreach (var kv in _active)
            {
                backup[kv.Key] = kv.Value.Clone();
            }

            UnregisterAll();

            var desired = new Dictionary<HotkeyAction, HotkeyBinding>();
            desired[HotkeyAction.ToggleRun] = toggle.Clone();
            desired[HotkeyAction.StopRun] = stop.Clone();
            desired[HotkeyAction.ToggleRecord] = record.Clone();

            var failed = new List<string>();
            foreach (var kv in desired)
            {
                if (_hwnd != IntPtr.Zero)
                {
                    bool ok = NativeInput.RegisterHotKey(
                        _hwnd,
                        (int)kv.Key,
                        kv.Value.Modifiers | NativeInput.MOD_NOREPEAT,
                        kv.Value.Vk);
                    if (!ok)
                    {
                        failed.Add(GetActionLabel(kv.Key) + " (" + kv.Value.ToDisplayString() + ")");
                    }
                    else
                    {
                        _active[kv.Key] = kv.Value;
                    }
                }
                else
                {
                    _active[kv.Key] = kv.Value;
                }
            }

            if (failed.Count > 0)
            {
                // Roll back to previous bindings if available
                UnregisterAll();
                foreach (var kv in backup)
                {
                    if (_hwnd != IntPtr.Zero)
                    {
                        if (NativeInput.RegisterHotKey(_hwnd, (int)kv.Key, kv.Value.Modifiers | NativeInput.MOD_NOREPEAT, kv.Value.Vk))
                        {
                            _active[kv.Key] = kv.Value;
                        }
                    }
                }
                errorMessage = "以下快捷键已被系统或其他软件占用：" + string.Join("、", failed.ToArray());
                return false;
            }

            return true;
        }

        public bool TryResolveMessage(int hotkeyId, out HotkeyAction action)
        {
            if (hotkeyId == (int)HotkeyAction.ToggleRun)
            {
                action = HotkeyAction.ToggleRun;
                return true;
            }
            if (hotkeyId == (int)HotkeyAction.StopRun)
            {
                action = HotkeyAction.StopRun;
                return true;
            }
            if (hotkeyId == (int)HotkeyAction.ToggleRecord)
            {
                action = HotkeyAction.ToggleRecord;
                return true;
            }
            action = HotkeyAction.ToggleRun;
            return false;
        }

        public static string GetActionLabel(HotkeyAction action)
        {
            if (action == HotkeyAction.ToggleRun) return "开始/暂停";
            if (action == HotkeyAction.StopRun) return "停止";
            if (action == HotkeyAction.ToggleRecord) return "录制";
            return action.ToString();
        }

        public void UnregisterAll()
        {
            if (_hwnd != IntPtr.Zero)
            {
                foreach (var kv in _active)
                {
                    NativeInput.UnregisterHotKey(_hwnd, (int)kv.Key);
                }
            }
            _active.Clear();
        }

        public void Dispose()
        {
            UnregisterAll();
            _hwnd = IntPtr.Zero;
        }
    }
}
