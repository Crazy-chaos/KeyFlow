using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using KeyFlow.Models;

namespace KeyFlow.Core
{
    public static class ConfigStore
    {
        public static string DefaultConfigPath
        {
            get
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                return Path.Combine(dir, "settings.json");
            }
        }

        public static AppConfig Load(string path)
        {
            try
            {
                if (!File.Exists(path))
                {
                    return AppConfig.CreateDefault();
                }

                string json = File.ReadAllText(path, Encoding.UTF8);
                var cfg = Deserialize<AppConfig>(json);
                if (cfg == null)
                {
                    return AppConfig.CreateDefault();
                }

                EnsureValidConfig(cfg);
                return cfg;
            }
            catch
            {
                return AppConfig.CreateDefault();
            }
        }

        public static void Save(AppConfig config, string path)
        {
            EnsureValidConfig(config);
            string json = PrettyPrintJson(Serialize(config));
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        public static void ExportProfile(MacroProfile profile, string path)
        {
            string json = PrettyPrintJson(Serialize(profile));
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        public static MacroProfile ImportProfile(string path)
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            var profile = Deserialize<MacroProfile>(json);
            if (profile == null)
            {
                throw new InvalidDataException("无法解析该方案文件。");
            }
            if (profile.Steps == null) profile.Steps = new System.Collections.Generic.List<MacroStep>();
            if (string.IsNullOrEmpty(profile.Name)) profile.Name = Path.GetFileNameWithoutExtension(path);
            return profile;
        }

        public static string Serialize<T>(T obj)
        {
            var serializer = new DataContractJsonSerializer(typeof(T));
            using (var ms = new MemoryStream())
            {
                serializer.WriteObject(ms, obj);
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static T Deserialize<T>(string json) where T : class
        {
            var serializer = new DataContractJsonSerializer(typeof(T));
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            using (var ms = new MemoryStream(bytes))
            {
                return serializer.ReadObject(ms) as T;
            }
        }

        private static void EnsureValidConfig(AppConfig cfg)
        {
            if (cfg.ToggleHotkey == null || cfg.ToggleHotkey.Vk == 0) cfg.ToggleHotkey = new HotkeyBinding(0, 0x77);
            if (cfg.StopHotkey == null || cfg.StopHotkey.Vk == 0) cfg.StopHotkey = new HotkeyBinding(0, 0x78);
            if (cfg.RecordHotkey == null || cfg.RecordHotkey.Vk == 0) cfg.RecordHotkey = new HotkeyBinding(0, 0x79);
            if (cfg.DefaultHoldMs < 10) cfg.DefaultHoldMs = 60;
            if (cfg.DefaultStepDelayMs < 1) cfg.DefaultStepDelayMs = 30;
            if (cfg.StopTimerMinutes < 0.5) cfg.StopTimerMinutes = 60.0;

            if (cfg.Profiles == null || cfg.Profiles.Count == 0)
            {
                var def = AppConfig.CreateDefault();
                cfg.Profiles = def.Profiles;
                cfg.ActiveProfileName = def.ActiveProfileName;
            }
            if (!cfg.RecordKeyboard && !cfg.RecordMouseClicks && !cfg.RecordMouseMove)
            {
                cfg.RecordKeyboard = true;
            }
            if (cfg.RecordMouseMoveMode != MouseMoveMode.Absolute && cfg.RecordMouseMoveMode != MouseMoveMode.Relative)
            {
                cfg.RecordMouseMoveMode = MouseMoveMode.Relative;
            }
            if (cfg.RecordMoveMinPixels < 3) cfg.RecordMoveMinPixels = 15;
        }

        public static string PrettyPrintJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return json;

            var sb = new StringBuilder(json.Length * 2);
            bool inQuotes = false;
            bool escaped = false;
            int indent = 0;

            for (int i = 0; i < json.Length; i++)
            {
                char ch = json[i];
                if (escaped)
                {
                    sb.Append(ch);
                    escaped = false;
                    continue;
                }

                if (ch == '\\' && inQuotes)
                {
                    sb.Append(ch);
                    escaped = true;
                    continue;
                }

                if (ch == '"')
                {
                    inQuotes = !inQuotes;
                    sb.Append(ch);
                    continue;
                }

                if (inQuotes)
                {
                    sb.Append(ch);
                    continue;
                }

                switch (ch)
                {
                    case '{':
                    case '[':
                        sb.Append(ch);
                        sb.AppendLine();
                        indent++;
                        AppendIndent(sb, indent);
                        break;
                    case '}':
                    case ']':
                        sb.AppendLine();
                        indent = Math.Max(0, indent - 1);
                        AppendIndent(sb, indent);
                        sb.Append(ch);
                        break;
                    case ',':
                        sb.Append(ch);
                        sb.AppendLine();
                        AppendIndent(sb, indent);
                        break;
                    case ':':
                        sb.Append(": ");
                        break;
                    default:
                        if (!char.IsWhiteSpace(ch)) sb.Append(ch);
                        break;
                }
            }
            return sb.ToString();
        }

        private static void AppendIndent(StringBuilder sb, int level)
        {
            for (int i = 0; i < level; i++)
            {
                sb.Append("  ");
            }
        }
    }
}
