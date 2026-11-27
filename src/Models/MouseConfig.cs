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

    [DataContract]
    public sealed class MouseClickerConfig
    {
        [DataMember(Order = 1)]
        public string Button { get; set; }

        [DataMember(Order = 2)]
        public bool DoubleClick { get; set; }

        [DataMember(Order = 3)]
        public int IntervalMs { get; set; }

        [DataMember(Order = 4)]
        public int HoldMs { get; set; }

        [DataMember(Order = 5)]
        public int JitterMs { get; set; }

        [DataMember(Order = 6)]
        public int MaxClicks { get; set; }

        [DataMember(Order = 7)]
        public bool UseFixedPosition { get; set; }

        [DataMember(Order = 8)]
        public int FixedX { get; set; }

        [DataMember(Order = 9)]
        public int FixedY { get; set; }

        [DataMember(Order = 10)]
        public bool EnableStopTimer { get; set; }

        [DataMember(Order = 11)]
        public double StopTimerMinutes { get; set; }

        [DataMember(Order = 12)]
        public bool SleepOnTimerEnd { get; set; }

        public MouseClickerConfig()
        {
            Button = MouseButtonKind.Left;
            DoubleClick = false;
            IntervalMs = 100;
            HoldMs = 25;
            JitterMs = 0;
            MaxClicks = 0;
            UseFixedPosition = false;
            FixedX = 0;
            FixedY = 0;
            EnableStopTimer = false;
            StopTimerMinutes = 30.0;
            SleepOnTimerEnd = false;
        }

        public MouseClickerConfig Clone()
        {
            return new MouseClickerConfig
            {
                Button = string.IsNullOrEmpty(Button) ? MouseButtonKind.Left : Button,
                DoubleClick = DoubleClick,
                IntervalMs = IntervalMs,
                HoldMs = HoldMs,
                JitterMs = JitterMs,
                MaxClicks = MaxClicks,
                UseFixedPosition = UseFixedPosition,
                FixedX = FixedX,
                FixedY = FixedY,
                EnableStopTimer = EnableStopTimer,
                StopTimerMinutes = StopTimerMinutes,
                SleepOnTimerEnd = SleepOnTimerEnd
            };
        }
    }
}
