using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace KeyFlow.Models
{
    [DataContract]
    public sealed class HotkeyBinding
    {
        // Win32 MOD_ALT=0x1, MOD_CONTROL=0x2, MOD_SHIFT=0x4, MOD_WIN=0x8
        [DataMember(Order = 1)]
        public uint Modifiers { get; set; }

        [DataMember(Order = 2)]
        public uint Vk { get; set; }

        public HotkeyBinding()
        {
        }

        public HotkeyBinding(uint modifiers, uint vk)
        {
            Modifiers = modifiers;
            Vk = vk;
        }

        public HotkeyBinding Clone()
        {
            return new HotkeyBinding(Modifiers, Vk);
        }

        public bool Matches(HotkeyBinding other)
        {
            if (other == null) return false;
            return Modifiers == other.Modifiers && Vk == other.Vk;
        }

        public string ToDisplayString()
        {
            if (Vk == 0) return "(未设置)";
            var parts = new List<string>();
            if ((Modifiers & 0x0002) != 0) parts.Add("Ctrl");
            if ((Modifiers & 0x0001) != 0) parts.Add("Alt");
            if ((Modifiers & 0x0004) != 0) parts.Add("Shift");
            if ((Modifiers & 0x0008) != 0) parts.Add("Win");
            parts.Add(KeyCatalog.GetDisplayName((ushort)Vk));
            return string.Join(" + ", parts.ToArray());
        }
    }

    [DataContract]
    public sealed class MacroProfile
    {
        [DataMember(Order = 1)]
        public string Name { get; set; }

        [DataMember(Order = 2)]
        public List<MacroStep> Steps { get; set; }

        [DataMember(Order = 3)]
        public int LoopIntervalMs { get; set; }

        [DataMember(Order = 4)]
        public int RepeatCount { get; set; }

        [DataMember(Order = 5)]
        public bool UseScanCode { get; set; }

        [DataMember(Order = 6)]
        public bool RunImmediately { get; set; }

        [DataMember(Order = 7)]
        public int LoopJitterMs { get; set; }

        public MacroProfile()
        {
            Name = "未命名方案";
            Steps = new List<MacroStep>();
            LoopIntervalMs = 1000;
            RepeatCount = 0;
            UseScanCode = true;
            RunImmediately = true;
            LoopJitterMs = 0;
        }

        public MacroProfile Clone(string newName)
        {
            var copy = new MacroProfile();
            copy.Name = string.IsNullOrEmpty(newName) ? Name : newName;
            copy.LoopIntervalMs = LoopIntervalMs;
            copy.RepeatCount = RepeatCount;
            copy.UseScanCode = UseScanCode;
            copy.RunImmediately = RunImmediately;
            copy.LoopJitterMs = LoopJitterMs;
            copy.Steps = new List<MacroStep>();
            if (Steps != null)
            {
                for (int i = 0; i < Steps.Count; i++)
                {
                    copy.Steps.Add(Steps[i].Clone());
                }
            }
            return copy;
        }

        public int EstimateDurationMs()
        {
            if (Steps == null || Steps.Count == 0) return 0;
            long total = 0;
            for (int i = 0; i < Steps.Count; i++)
            {
                var s = Steps[i];
                if (s == null) continue;
                if (s.Kind == MacroStepKind.Delay)
                {
                    total += Math.Max(1, s.DelayMs);
                }
                else if (s.Kind == MacroStepKind.MouseMove)
                {
                    total += Math.Max(0, s.MoveDurationMs);
                }
                else if (s.Kind == MacroStepKind.MouseClick)
                {
                    if (s.MoveMode != MouseMoveMode.Current && s.MoveDurationMs > 0)
                    {
                        total += s.MoveDurationMs;
                    }
                    int hold = Math.Max(5, s.HoldMs);
                    total += s.DoubleClick ? (hold * 2 + 35) : hold;
                }
                else if (s.Kind == MacroStepKind.KeyPress)
                {
                    total += Math.Max(10, s.HoldMs);
                    var sorted = KeyCatalog.SortChordKeys(s.Keys ?? new List<ushort>());
                    if (sorted.Count > 1)
                    {
                        for (int k = 0; k < sorted.Count - 1; k++)
                        {
                            if (KeyCatalog.IsModifier(sorted[k]))
                            {
                                total += 8;
                            }
                        }
                    }
                }
            }
            return (int)Math.Min(int.MaxValue, total);
        }
    }

    [DataContract]
    public sealed class AppConfig
    {
        [DataMember(Order = 1)]
        public HotkeyBinding ToggleHotkey { get; set; }

        [DataMember(Order = 2)]
        public HotkeyBinding StopHotkey { get; set; }

        [DataMember(Order = 3)]
        public HotkeyBinding RecordHotkey { get; set; }

        [DataMember(Order = 4)]
        public bool AlwaysOnTop { get; set; }

        [DataMember(Order = 5)]
        public bool RecordKeepRealDelays { get; set; }

        [DataMember(Order = 6)]
        public int DefaultHoldMs { get; set; }

        [DataMember(Order = 7)]
        public int DefaultStepDelayMs { get; set; }

        [DataMember(Order = 8)]
        public bool EnableStopTimer { get; set; }

        [DataMember(Order = 9)]
        public double StopTimerMinutes { get; set; }

        [DataMember(Order = 10)]
        public bool SleepOnTimerEnd { get; set; }

        [DataMember(Order = 11)]
        public string ActiveProfileName { get; set; }

        [DataMember(Order = 12)]
        public List<MacroProfile> Profiles { get; set; }

        [DataMember(Order = 13)]
        public bool RecordKeyboard { get; set; }

        [DataMember(Order = 14)]
        public bool RecordMouseClicks { get; set; }

        [DataMember(Order = 15)]
        public bool RecordMouseMove { get; set; }

        [DataMember(Order = 16)]
        public string RecordMouseMoveMode { get; set; }

        [DataMember(Order = 17)]
        public int RecordMoveMinPixels { get; set; }

        public AppConfig()
        {
            ToggleHotkey = new HotkeyBinding(0, 0x77); // F8
            StopHotkey = new HotkeyBinding(0, 0x78);   // F9
            RecordHotkey = new HotkeyBinding(0, 0x79); // F10
            AlwaysOnTop = true;
            RecordKeepRealDelays = true;
            DefaultHoldMs = 60;
            DefaultStepDelayMs = 30;
            EnableStopTimer = false;
            StopTimerMinutes = 60.0;
            SleepOnTimerEnd = false;
            ActiveProfileName = "默认挂机 (每20秒按3)";
            Profiles = new List<MacroProfile>();
            RecordKeyboard = true;
            RecordMouseClicks = true;
            RecordMouseMove = false;
            RecordMouseMoveMode = MouseMoveMode.Relative;
            RecordMoveMinPixels = 15;
        }

        public static AppConfig CreateDefault()
        {
            var cfg = new AppConfig();

            var p1 = new MacroProfile();
            p1.Name = "默认挂机 (每20秒按3)";
            p1.LoopIntervalMs = 20000;
            p1.RepeatCount = 0;
            p1.UseScanCode = true;
            p1.RunImmediately = true;
            p1.Steps.Add(MacroStep.CreateKeyPress(new ushort[] { 0x33 }, 60, "按 3"));
            cfg.Profiles.Add(p1);

            var p2 = new MacroProfile();
            p2.Name = "鼠标左键连点 (每100ms)";
            p2.LoopIntervalMs = 100;
            p2.RepeatCount = 0;
            p2.UseScanCode = true;
            p2.RunImmediately = true;
            p2.Steps.Add(MacroStep.CreateMouseClick(MouseButtonKind.Left, 25, false, MouseMoveMode.Current, 0, 0, 0, "左键连点"));
            cfg.Profiles.Add(p2);

            var p3 = new MacroProfile();
            p3.Name = "键鼠混合流程 (按3→移鼠→左键)";
            p3.LoopIntervalMs = 2000;
            p3.RepeatCount = 0;
            p3.UseScanCode = true;
            p3.RunImmediately = true;
            p3.Steps.Add(MacroStep.CreateKeyPress(new ushort[] { 0x33 }, 60, "按键 3"));
            p3.Steps.Add(MacroStep.CreateDelay(30, "间隔 30ms"));
            p3.Steps.Add(MacroStep.CreateMouseMove(MouseMoveMode.Relative, 80, 0, 40, "右移 80px"));
            p3.Steps.Add(MacroStep.CreateMouseClick(MouseButtonKind.Left, 25, false, MouseMoveMode.Current, 0, 0, 0, "左键点击"));
            cfg.Profiles.Add(p3);

            cfg.ActiveProfileName = p1.Name;
            return cfg;
        }
    }
}
