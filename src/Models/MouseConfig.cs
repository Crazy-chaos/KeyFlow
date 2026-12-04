using System.Runtime.Serialization;

namespace KeyFlow.Models
{
    public static class MouseButtonKind
    {
        public const string Left = "Left";
        public const string Right = "Right";
        public const string Middle = "Middle";
        public const string X1 = "X1";
        public const string X2 = "X2";

        public static string GetDisplayName(string button)
        {
            if (button == Right) return "鼠标右键";
            if (button == Middle) return "鼠标中键";
            if (button == X1) return "鼠标侧键1 (后退)";
            if (button == X2) return "鼠标侧键2 (前进)";
            return "鼠标左键";
        }
    }

    public static class MouseMoveMode
    {
        public const string Current = "Current";
        public const string Absolute = "Absolute";
        public const string Relative = "Relative";

        public static string GetDisplayName(string mode)
        {
            if (mode == Absolute) return "固定坐标";
            if (mode == Relative) return "相对移动";
            return "当前位置";
        }
    }
}
