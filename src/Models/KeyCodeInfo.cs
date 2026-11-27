using System;
using System.Collections.Generic;

namespace KeyFlow.Models
{
    public sealed class KeyCodeInfo
    {
        public ushort Vk { get; private set; }
        public string Name { get; private set; }
        public string CapLabel { get; private set; }
        public ushort DefaultScanCode { get; private set; }
        public bool IsExtended { get; private set; }
        public bool IsModifier { get; private set; }

        public KeyCodeInfo(ushort vk, string name, string capLabel, ushort defaultScanCode, bool isExtended, bool isModifier)
        {
            Vk = vk;
            Name = name;
            CapLabel = capLabel;
            DefaultScanCode = defaultScanCode;
            IsExtended = isExtended;
            IsModifier = isModifier;
        }
    }

    public static class KeyCatalog
    {
        private static readonly Dictionary<ushort, KeyCodeInfo> _byVk = new Dictionary<ushort, KeyCodeInfo>();
        private static readonly List<KeyCodeInfo> _all = new List<KeyCodeInfo>();

        static KeyCatalog()
        {
            // Function row
            Add(0x1B, "Esc", "Esc", 0x01, false, false);
            Add(0x70, "F1", "F1", 0x3B, false, false);
            Add(0x71, "F2", "F2", 0x3C, false, false);
            Add(0x72, "F3", "F3", 0x3D, false, false);
            Add(0x73, "F4", "F4", 0x3E, false, false);
            Add(0x74, "F5", "F5", 0x3F, false, false);
            Add(0x75, "F6", "F6", 0x40, false, false);
            Add(0x76, "F7", "F7", 0x41, false, false);
            Add(0x77, "F8", "F8", 0x42, false, false);
            Add(0x78, "F9", "F9", 0x43, false, false);
            Add(0x79, "F10", "F10", 0x44, false, false);
            Add(0x7A, "F11", "F11", 0x57, false, false);
            Add(0x7B, "F12", "F12", 0x58, false, false);

            // System keys
            Add(0x2C, "PrtSc", "PrtSc", 0x37, true, false);
            Add(0x91, "ScrLk", "ScrLk", 0x46, false, false);
            Add(0x13, "Pause", "Pause", 0x45, false, false);

            // Number row
            Add(0xC0, "`", "` ~", 0x29, false, false);
            Add(0x31, "1", "1", 0x02, false, false);
            Add(0x32, "2", "2", 0x03, false, false);
            Add(0x33, "3", "3", 0x04, false, false);
            Add(0x34, "4", "4", 0x05, false, false);
            Add(0x35, "5", "5", 0x06, false, false);
            Add(0x36, "6", "6", 0x07, false, false);
            Add(0x37, "7", "7", 0x08, false, false);
            Add(0x38, "8", "8", 0x09, false, false);
            Add(0x39, "9", "9", 0x0A, false, false);
            Add(0x30, "0", "0", 0x0B, false, false);
            Add(0xBD, "-", "- _", 0x0C, false, false);
            Add(0xBB, "=", "= +", 0x0D, false, false);
            Add(0x08, "Backspace", "Backspace", 0x0E, false, false);

            // Top alpha row
            Add(0x09, "Tab", "Tab", 0x0F, false, false);
            Add(0x51, "Q", "Q", 0x10, false, false);
            Add(0x57, "W", "W", 0x11, false, false);
            Add(0x45, "E", "E", 0x12, false, false);
            Add(0x52, "R", "R", 0x13, false, false);
            Add(0x54, "T", "T", 0x14, false, false);
            Add(0x59, "Y", "Y", 0x15, false, false);
            Add(0x55, "U", "U", 0x16, false, false);
            Add(0x49, "I", "I", 0x17, false, false);
            Add(0x4F, "O", "O", 0x18, false, false);
            Add(0x50, "P", "P", 0x19, false, false);
            Add(0xDB, "[", "[ {", 0x1A, false, false);
            Add(0xDD, "]", "] }", 0x1B, false, false);
            Add(0xDC, "\\", "\\ |", 0x2B, false, false);

            // Home row
            Add(0x14, "CapsLock", "Caps", 0x3A, false, false);
            Add(0x41, "A", "A", 0x1E, false, false);
            Add(0x53, "S", "S", 0x1F, false, false);
            Add(0x44, "D", "D", 0x20, false, false);
            Add(0x46, "F", "F", 0x21, false, false);
            Add(0x47, "G", "G", 0x22, false, false);
            Add(0x48, "H", "H", 0x23, false, false);
            Add(0x4A, "J", "J", 0x24, false, false);
            Add(0x4B, "K", "K", 0x25, false, false);
            Add(0x4C, "L", "L", 0x26, false, false);
            Add(0xBA, ";", "; :", 0x27, false, false);
            Add(0xDE, "'", "' \"", 0x28, false, false);
            Add(0x0D, "Enter", "Enter", 0x1C, false, false);

            // Bottom alpha row
            Add(0xA0, "LShift", "LShift", 0x2A, false, true);
            Add(0x5A, "Z", "Z", 0x2C, false, false);
            Add(0x58, "X", "X", 0x2D, false, false);
            Add(0x43, "C", "C", 0x2E, false, false);
            Add(0x56, "V", "V", 0x2F, false, false);
            Add(0x42, "B", "B", 0x30, false, false);
            Add(0x4E, "N", "N", 0x31, false, false);
            Add(0x4D, "M", "M", 0x32, false, false);
            Add(0xBC, ",", ", <", 0x33, false, false);
            Add(0xBE, ".", ". >", 0x34, false, false);
            Add(0xBF, "/", "/ ?", 0x35, false, false);
            Add(0xA1, "RShift", "RShift", 0x36, false, true);

            // Bottom modifier row
            Add(0xA2, "LCtrl", "LCtrl", 0x1D, false, true);
            Add(0x5B, "LWin", "LWin", 0x5B, true, true);
            Add(0xA4, "LAlt", "LAlt", 0x38, false, true);
            Add(0x20, "Space", "Space", 0x39, false, false);
            Add(0xA5, "RAlt", "RAlt", 0x38, true, true);
            Add(0x5C, "RWin", "RWin", 0x5C, true, true);
            Add(0x5D, "Menu", "Menu", 0x5D, true, false);
            Add(0xA3, "RCtrl", "RCtrl", 0x1D, true, true);

            // Navigation cluster
            Add(0x2D, "Insert", "Ins", 0x52, true, false);
            Add(0x24, "Home", "Home", 0x47, true, false);
            Add(0x21, "PageUp", "PgUp", 0x49, true, false);
            Add(0x2E, "Delete", "Del", 0x53, true, false);
            Add(0x23, "End", "End", 0x4F, true, false);
            Add(0x22, "PageDown", "PgDn", 0x51, true, false);

            // Arrow keys
            Add(0x26, "Up", "↑", 0x48, true, false);
            Add(0x25, "Left", "←", 0x4B, true, false);
            Add(0x28, "Down", "↓", 0x50, true, false);
            Add(0x27, "Right", "→", 0x4D, true, false);

            // Numpad
            Add(0x90, "NumLock", "Num", 0x45, true, false);
            Add(0x6F, "Num/", "/", 0x35, true, false);
            Add(0x6A, "Num*", "*", 0x37, false, false);
            Add(0x6D, "Num-", "-", 0x4A, false, false);
            Add(0x67, "Num7", "7", 0x47, false, false);
            Add(0x68, "Num8", "8", 0x48, false, false);
            Add(0x69, "Num9", "9", 0x49, false, false);
            Add(0x6B, "Num+", "+", 0x4E, false, false);
            Add(0x64, "Num4", "4", 0x4B, false, false);
            Add(0x65, "Num5", "5", 0x4C, false, false);
            Add(0x66, "Num6", "6", 0x4D, false, false);
            Add(0x61, "Num1", "1", 0x4F, false, false);
            Add(0x62, "Num2", "2", 0x50, false, false);
            Add(0x63, "Num3", "3", 0x51, false, false);
            Add(0x60, "Num0", "0", 0x52, false, false);
            Add(0x6E, "Num.", ".", 0x53, false, false);
        }

        private static void Add(ushort vk, string name, string capLabel, ushort scan, bool extended, bool isModifier)
        {
            var info = new KeyCodeInfo(vk, name, capLabel, scan, extended, isModifier);
            _byVk[vk] = info;
            _all.Add(info);
        }

        public static IList<KeyCodeInfo> All
        {
            get { return _all; }
        }

        public static ushort NormalizeVk(ushort vk)
        {
            // Map generic modifier VKs to left variants so chords and UI stay consistent
            if (vk == 0x10) return 0xA0; // VK_SHIFT -> VK_LSHIFT
            if (vk == 0x11) return 0xA2; // VK_CONTROL -> VK_LCONTROL
            if (vk == 0x12) return 0xA4; // VK_MENU -> VK_LMENU
            return vk;
        }

        public static KeyCodeInfo GetByVk(ushort vk)
        {
            ushort norm = NormalizeVk(vk);
            KeyCodeInfo info;
            if (_byVk.TryGetValue(norm, out info))
            {
                return info;
            }
            return null;
        }

        public static string GetDisplayName(ushort vk)
        {
            var info = GetByVk(vk);
            if (info != null) return info.Name;
            return string.Format("VK_0x{0:X2}", vk);
        }

        public static bool IsModifier(ushort vk)
        {
            var info = GetByVk(vk);
            return info != null && info.IsModifier;
        }

        public static bool IsExtended(ushort vk)
        {
            var info = GetByVk(vk);
            return info != null && info.IsExtended;
        }

        public static int GetModifierOrder(ushort vk)
        {
            ushort norm = NormalizeVk(vk);
            if (norm == 0xA2 || norm == 0xA3) return 1; // Ctrl
            if (norm == 0xA4 || norm == 0xA5) return 2; // Alt
            if (norm == 0xA0 || norm == 0xA1) return 3; // Shift
            if (norm == 0x5B || norm == 0x5C) return 4; // Win
            return 100;
        }

        public static List<ushort> SortChordKeys(IEnumerable<ushort> vks)
        {
            var unique = new List<ushort>();
            var seen = new HashSet<ushort>();
            foreach (ushort raw in vks)
            {
                ushort norm = NormalizeVk(raw);
                if (seen.Add(norm))
                {
                    unique.Add(norm);
                }
            }
            unique.Sort(delegate(ushort a, ushort b)
            {
                int oa = GetModifierOrder(a);
                int ob = GetModifierOrder(b);
                if (oa != ob) return oa.CompareTo(ob);
                return a.CompareTo(b);
            });
            return unique;
        }

        public static string FormatChord(IEnumerable<ushort> vks)
        {
            var sorted = SortChordKeys(vks);
            if (sorted.Count == 0) return "(未选择按键)";
            var parts = new string[sorted.Count];
            for (int i = 0; i < sorted.Count; i++)
            {
                parts[i] = GetDisplayName(sorted[i]);
            }
            return string.Join(" + ", parts);
        }
    }
}
