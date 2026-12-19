using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace MemOptLite
{
    // Lite 版只保留三个功能相关的配置：自动优化、开机自启与上次优化时间。
    internal sealed class Settings
    {
        public bool AutoOptimize = true;
        public int ThresholdPercent = 80;
        public int IntervalMinutes = 15;
        public bool StartupInitialized = false;
        public long LastOptimizeUtcTicks = 0;

        public static string FilePath
        {
            get
            {
                string testDir = Environment.GetEnvironmentVariable("MEMOPT_LITE_DATA_DIR");
                if (!string.IsNullOrEmpty(testDir)) return Path.Combine(testDir, "MemOptLiteSetting.ini");
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MemOptLiteSetting.ini");
            }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string path = FilePath;
                if (!File.Exists(path)) return s;
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string key = line.Substring(0, eq).Trim();
                    string value = line.Substring(eq + 1).Trim();
                    if (key.Equals("AutoOptimize", StringComparison.OrdinalIgnoreCase))
                    {
                        s.AutoOptimize = value == "1" || value.Equals("True", StringComparison.OrdinalIgnoreCase);
                    }
                    else if (key.Equals("ThresholdPercent", StringComparison.OrdinalIgnoreCase))
                    {
                        int v;
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                            s.ThresholdPercent = Math.Max(50, Math.Min(99, v));
                    }
                    else if (key.Equals("IntervalMinutes", StringComparison.OrdinalIgnoreCase))
                    {
                        int v;
                        if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                            s.IntervalMinutes = Math.Max(1, Math.Min(240, v));
                    }
                    else if (key.Equals("StartupInitialized", StringComparison.OrdinalIgnoreCase))
                    {
                        s.StartupInitialized = value == "1" || value.Equals("True", StringComparison.OrdinalIgnoreCase);
                    }
                    else if (key.Equals("LastOptimizeUtcTicks", StringComparison.OrdinalIgnoreCase))
                    {
                        long v;
                        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out v))
                            s.LastOptimizeUtcTicks = Math.Max(0, v);
                    }
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = FilePath;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("AutoOptimize=" + (AutoOptimize ? "True" : "False"));
                sb.AppendLine("ThresholdPercent=" + ThresholdPercent.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("IntervalMinutes=" + IntervalMinutes.ToString(CultureInfo.InvariantCulture));
                sb.AppendLine("StartupInitialized=" + (StartupInitialized ? "True" : "False"));
                sb.AppendLine("LastOptimizeUtcTicks=" + LastOptimizeUtcTicks.ToString(CultureInfo.InvariantCulture));
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
