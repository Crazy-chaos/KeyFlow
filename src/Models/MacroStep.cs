using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace KeyFlow.Models
{
    public static class MacroStepKind
    {
        public const string KeyPress = "KeyPress";
        public const string Delay = "Delay";
        public const string KeyDown = "KeyDown";
        public const string KeyUp = "KeyUp";
        public const string MouseClick = "MouseClick";
    }

    [DataContract]
    public sealed class MacroStep
    {
        [DataMember(Order = 1)]
        public string Kind { get; set; }

        [DataMember(Order = 2)]
        public List<ushort> Keys { get; set; }

        [DataMember(Order = 3)]
        public int HoldMs { get; set; }

        [DataMember(Order = 4)]
        public int DelayMs { get; set; }

        [DataMember(Order = 5)]
        public string Note { get; set; }

        [DataMember(Order = 6)]
        public string MouseButton { get; set; }

        public MacroStep()
        {
            Kind = MacroStepKind.KeyPress;
            Keys = new List<ushort>();
            HoldMs = 60;
            DelayMs = 30;
            Note = string.Empty;
            MouseButton = MouseButtonKind.Left;
        }

        public static MacroStep CreateKeyPress(IEnumerable<ushort> vks, int holdMs, string note)
        {
            var step = new MacroStep();
            step.Kind = MacroStepKind.KeyPress;
            step.Keys = KeyCatalog.SortChordKeys(vks);
            step.HoldMs = Math.Max(10, holdMs);
            step.DelayMs = 0;
            step.Note = note ?? string.Empty;
            return step;
        }

        public static MacroStep CreateDelay(int delayMs, string note)
        {
            var step = new MacroStep();
            step.Kind = MacroStepKind.Delay;
            step.Keys = new List<ushort>();
            step.HoldMs = 0;
            step.DelayMs = Math.Max(1, delayMs);
            step.Note = note ?? string.Empty;
            return step;
        }

        public static MacroStep CreateKeyState(bool keyDown, IEnumerable<ushort> vks, string note)
        {
            var step = new MacroStep();
            step.Kind = keyDown ? MacroStepKind.KeyDown : MacroStepKind.KeyUp;
            step.Keys = KeyCatalog.SortChordKeys(vks);
            step.HoldMs = 0;
            step.DelayMs = 0;
            step.Note = note ?? string.Empty;
            return step;
        }

        public static MacroStep CreateMouseClick(string button, int holdMs, string note)
        {
            var step = new MacroStep();
            step.Kind = MacroStepKind.MouseClick;
            step.MouseButton = string.IsNullOrEmpty(button) ? MouseButtonKind.Left : button;
            step.HoldMs = Math.Max(10, holdMs);
            step.DelayMs = 0;
            step.Note = note ?? string.Empty;
            return step;
        }

        public MacroStep Clone()
        {
            var copy = new MacroStep();
            copy.Kind = Kind;
            copy.Keys = Keys != null ? new List<ushort>(Keys) : new List<ushort>();
            copy.HoldMs = HoldMs;
            copy.DelayMs = DelayMs;
            copy.Note = Note ?? string.Empty;
            copy.MouseButton = string.IsNullOrEmpty(MouseButton) ? MouseButtonKind.Left : MouseButton;
            return copy;
        }

        public string GetTypeLabel()
        {
            if (Kind == MacroStepKind.Delay) return "延时";
            if (Kind == MacroStepKind.MouseClick) return "鼠标";
            if (Kind == MacroStepKind.KeyDown) return "按住";
            if (Kind == MacroStepKind.KeyUp) return "松开";
            if (Keys != null && Keys.Count > 1) return "组合键";
            return "按键";
        }

        public string GetContentSummary()
        {
            if (Kind == MacroStepKind.Delay)
            {
                return string.Format("等待 {0} ms", DelayMs);
            }
            if (Kind == MacroStepKind.MouseClick)
            {
                return MouseButtonKind.GetDisplayName(MouseButton);
            }
            string chord = KeyCatalog.FormatChord(Keys ?? new List<ushort>());
            if (Kind == MacroStepKind.KeyDown) return "按住 " + chord;
            if (Kind == MacroStepKind.KeyUp) return "松开 " + chord;
            return chord;
        }

        public string GetTimingSummary()
        {
            if (Kind == MacroStepKind.Delay) return DelayMs + " ms";
            if (Kind == MacroStepKind.KeyPress || Kind == MacroStepKind.MouseClick) return "按下 " + HoldMs + " ms";
            return "-";
        }
    }
}
