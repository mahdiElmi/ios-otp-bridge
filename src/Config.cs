using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace OtpBridge
{
    public class AppConfig
    {
        public int Port { get; set; }
        public string Token { get; set; }
        public int TtlSeconds { get; set; }
        public string PasteMode { get; set; } // "type" or "clipboard"
        public int TypeDelayMs { get; set; }
        public bool AutoCopyToClipboard { get; set; }
        public double? PillLeft { get; set; }
        public double? PillTop { get; set; }

        public AppConfig()
        {
            Port = 47821;
            Token = "";
            TtlSeconds = 120;
            PasteMode = "type";
            TypeDelayMs = 35;
            AutoCopyToClipboard = false;
            PillLeft = null;
            PillTop = null;
        }
    }

    public static class ConfigManager
    {
        private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "IosOtpBridge";

        public static string BaseDir
        {
            get { return AppDomain.CurrentDomain.BaseDirectory; }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(BaseDir, "config.json"); }
        }

        public static AppConfig LoadOrCreate()
        {
            AppConfig cfg = null;
            if (File.Exists(ConfigPath))
            {
                try
                {
                    string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    cfg = ser.Deserialize<AppConfig>(json);
                }
                catch
                {
                    cfg = null;
                }
            }

            bool dirty = false;
            if (cfg == null)
            {
                cfg = new AppConfig();
                dirty = true;
            }

            if (cfg.Port <= 0 || cfg.Port > 65535)
            {
                cfg.Port = 47821;
                dirty = true;
            }

            if (string.IsNullOrWhiteSpace(cfg.Token))
            {
                cfg.Token = GenerateToken(16);
                dirty = true;
            }

            if (cfg.TtlSeconds < 15 || cfg.TtlSeconds > 600)
            {
                cfg.TtlSeconds = 120;
                dirty = true;
            }

            if (cfg.PasteMode != "type" && cfg.PasteMode != "clipboard")
            {
                cfg.PasteMode = "type";
                dirty = true;
            }

            if (cfg.TypeDelayMs < 5 || cfg.TypeDelayMs > 150)
            {
                cfg.TypeDelayMs = 35;
                dirty = true;
            }

            if (dirty)
            {
                Save(cfg);
            }

            return cfg;
        }

        public static void Save(AppConfig cfg)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("{");
                sb.AppendLine("  \"Port\": " + cfg.Port + ",");
                sb.AppendLine("  \"Token\": \"" + EscapeJson(cfg.Token) + "\",");
                sb.AppendLine("  \"TtlSeconds\": " + cfg.TtlSeconds + ",");
                sb.AppendLine("  \"PasteMode\": \"" + EscapeJson(cfg.PasteMode) + "\",");
                sb.AppendLine("  \"TypeDelayMs\": " + cfg.TypeDelayMs + ",");
                sb.AppendLine("  \"AutoCopyToClipboard\": " + (cfg.AutoCopyToClipboard ? "true" : "false") + ",");
                sb.AppendLine("  \"PillLeft\": " + (cfg.PillLeft.HasValue ? cfg.PillLeft.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "null") + ",");
                sb.AppendLine("  \"PillTop\": " + (cfg.PillTop.HasValue ? cfg.PillTop.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "null"));
                sb.AppendLine("}");
                File.WriteAllText(ConfigPath, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
            }
        }

        public static string GenerateToken(int byteCount)
        {
            byte[] bytes = new byte[byteCount];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(bytes);
            }
            StringBuilder sb = new StringBuilder(byteCount * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }

        public static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(RunValueName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetStartupEnabled(bool enabled)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, true))
                {
                    if (key == null) return;
                    if (enabled)
                    {
                        string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                        key.SetValue(RunValueName, "\"" + exePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(RunValueName, false);
                    }
                }
            }
            catch
            {
            }
        }

        public static string EscapeJson(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32)
                        {
                            sb.Append("\\u" + ((int)c).ToString("x4"));
                        }
                        else
                        {
                            sb.Append(c);
                        }
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
