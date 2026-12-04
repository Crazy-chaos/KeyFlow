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
        public const string MouseDown = "MouseDown";
        public const string MouseUp = "MouseUp";
        public const string MouseMove = "MouseMove";
        public const string MouseWheel = "MouseWheel";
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

        [DataMember(Order = 7)]
        public bool DoubleClick { get; set; }

        [DataMember(Order = 8)]
        public string MoveMode { get; set; }

        [DataMember(Order = 9)]
        public int MouseX { get; set; }

        [DataMember(Order = 10)]
        public int MouseY { get; set; }

        [DataMember(Order = 11)]
        public int MoveDurationMs { get; set; }

        [DataMember(Order = 12)]
        public int WheelDelta { get; set; }

        public MacroStep()
        {
            Kind = MacroStepKind.KeyPress;
            Keys = new List<ushort>();
            HoldMs = 60;
            DelayMs = 30;
            Note = string.Empty;
            MouseButton = MouseButtonKind.Left;
            DoubleClick = false;
            MoveMode = MouseMoveMode.Current;
            MouseX = 0;
            MouseY = 0;
            MoveDurationMs = 0;
            WheelDelta = 0;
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

        public static MacroStep CreateMouseClick(
            string button,
            int holdMs,
            bool doubleClick,
            string moveMode,
            int x,
            int y,
            int moveDurationMs,
            string note)
        {
            var step = new MacroStep();
            step.Kind = MacroStepKind.MouseClick;
            step.MouseButton = string.IsNullOrEmpty(button) ? MouseButtonKind.Left : button;
            step.HoldMs = Math.Max(5, holdMs);
            step.DoubleClick = doubleClick;
            step.MoveMode = string.IsNullOrEmpty(moveMode) ? MouseMoveMode.Current : moveMode;
            step.MouseX = x;
            step.MouseY = y;
            step.MoveDurationMs = Math.Max(0, moveDurationMs);
            step.DelayMs = 0;
            step.Note = note ?? string.Empty;
            return step;
        }

        public static MacroStep CreateMouseClick(string button, int holdMs, string note)
        {
            return CreateMouseClick(button, holdMs, false, MouseMoveMode.Current, 0, 0, 0, note);
        }

        public static MacroStep CreateMouseState(bool isDown, string button, string moveMode, int x, int y, string note)
        {
            var step = new MacroStep();
            step.Kind = isDown ? MacroStepKind.MouseDown : MacroStepKind.MouseUp;
            step.MouseButton = string.IsNullOrEmpty(button) ? MouseButtonKind.Left : button;
            step.MoveMode = string.IsNullOrEmpty(moveMode) ? MouseMoveMode.Current : moveMode;
            step.MouseX = x;
            step.MouseY = y;
            step.HoldMs = 0;
            step.DelayMs = 0;
            step.Note = note ?? string.Empty;
            return step;
        }

        public static MacroStep CreateMouseMove(string moveMode, int x, int y, int moveDurationMs, string note)
        {
            var step = new MacroStep();
            step.Kind = MacroStepKind.MouseMove;
            step.MoveMode = (moveMode == MouseMoveMode.Absolute) ? MouseMoveMode.Absolute : MouseMoveMode.Relative;
            step.MouseX = x;
            step.MouseY = y;
            step.MoveDurationMs = Math.Max(0, moveDurationMs);
            step.HoldMs = 0;
            step.DelayMs = 0;
            step.Note = note ?? string.Empty;
            return step;
        }

        public static MacroStep CreateMouseWheel(int wheelDelta, string note)
        {
            var step = new MacroStep();
            step.Kind = MacroStepKind.MouseWheel;
            step.WheelDelta = wheelDelta;
            step.HoldMs = 0;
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
            copy.DoubleClick = DoubleClick;
            copy.MoveMode = string.IsNullOrEmpty(MoveMode) ? MouseMoveMode.Current : MoveMode;
            copy.MouseX = MouseX;
            copy.MouseY = MouseY;
            copy.MoveDurationMs = MoveDurationMs;
            copy.WheelDelta = WheelDelta;
            return copy;
        }

        public bool IsMouseStep()
        {
            return Kind == MacroStepKind.MouseClick ||
                   Kind == MacroStepKind.MouseDown ||
                   Kind == MacroStepKind.MouseUp ||
                   Kind == MacroStepKind.MouseMove ||
                   Kind == MacroStepKind.MouseWheel;
        }

        public string GetTypeLabel()
        {
            if (Kind == MacroStepKind.Delay) return "延时";
            if (Kind == MacroStepKind.MouseClick) return DoubleClick ? "鼠标双击" : "鼠标点击";
            if (Kind == MacroStepKind.MouseDown) return "鼠标按住";
            if (Kind == MacroStepKind.MouseUp) return "鼠标松开";
            if (Kind == MacroStepKind.MouseMove) return "鼠标移动";
            if (Kind == MacroStepKind.MouseWheel) return "鼠标滚轮";
            if (Kind == MacroStepKind.KeyDown) return "按键按住";
            if (Kind == MacroStepKind.KeyUp) return "按键松开";
            if (Keys != null && Keys.Count > 1) return "组合键";
            return "按键";
        }

        public string GetContentSummary()
        {
            if (Kind == MacroStepKind.Delay)
            {
                return string.Format("等待 {0} ms", DelayMs);
            }
            if (Kind == MacroStepKind.MouseMove)
            {
                if (MoveMode == MouseMoveMode.Absolute)
                {
                    return string.Format("移至坐标 ({0}, {1})", MouseX, MouseY);
                }
                return string.Format("相对移动 (ΔX:{0:+0;-0;0}, ΔY:{1:+0;-0;0})", MouseX, MouseY);
            }
            if (Kind == MacroStepKind.MouseWheel)
            {
                int notches = WheelDelta / 120;
                if (notches == 0) notches = WheelDelta >= 0 ? 1 : -1;
                return notches > 0
                    ? string.Format("滚轮向上 {0} 格", notches)
                    : string.Format("滚轮向下 {0} 格", -notches);
            }
            if (Kind == MacroStepKind.MouseClick || Kind == MacroStepKind.MouseDown || Kind == MacroStepKind.MouseUp)
            {
                string btn = MouseButtonKind.GetDisplayName(MouseButton);
                string action = Kind == MacroStepKind.MouseDown ? "按住" : (Kind == MacroStepKind.MouseUp ? "松开" : (DoubleClick ? "双击" : "单击"));
                string pos = string.Empty;
                if (MoveMode == MouseMoveMode.Absolute)
                {
                    pos = string.Format(" @ ({0}, {1})", MouseX, MouseY);
                }
                else if (MoveMode == MouseMoveMode.Relative)
                {
                    pos = string.Format(" @ Δ({0:+0;-0;0}, {1:+0;-0;0})", MouseX, MouseY);
                }
                return btn + action + pos;
            }
            string chord = KeyCatalog.FormatChord(Keys ?? new List<ushort>());
            if (Kind == MacroStepKind.KeyDown) return "按住 " + chord;
            if (Kind == MacroStepKind.KeyUp) return "松开 " + chord;
            return chord;
        }

        public string GetTimingSummary()
        {
            if (Kind == MacroStepKind.Delay) return DelayMs + " ms";
            if (Kind == MacroStepKind.MouseMove) return MoveDurationMs > 0 ? ("平滑 " + MoveDurationMs + " ms") : "瞬移";
            if (Kind == MacroStepKind.MouseClick)
            {
                string hold = "按下 " + HoldMs + " ms";
                if (MoveDurationMs > 0 && MoveMode != MouseMoveMode.Current)
                {
                    return string.Format("移{0}+按{1}ms", MoveDurationMs, HoldMs);
                }
                return DoubleClick ? ("双击 " + HoldMs + " ms") : hold;
            }
            if (Kind == MacroStepKind.KeyPress) return "按下 " + HoldMs + " ms";
            return "-";
        }
    }
}
