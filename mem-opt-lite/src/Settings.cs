using System;
using System.Globalization;
using System.IO;
using System.Text;
using MemOpt.Shared;

namespace MemOptLite
{
    // Lite 版只保留功能相关的配置：自动优化、开机自启、上次优化时间与界面语言。
    internal sealed class Settings
    {
        public bool AutoOptimize = true;
        public int ThresholdPercent = 80;
        public int IntervalMinutes = 15;
        public bool StartupInitialized = false;
        public long LastOptimizeUtcTicks = 0;
        // 界面语言：zh-CN（默认，兼容旧配置）或 en-US。
        public string Language = LiteLoc.Chinese;
        // 节日彩蛋与主题配置（与完整版共用键名与默认值）。
        public FestivalOptions Festival = new FestivalOptions();

        public static string FilePath
        {
            get
            {
                string testDir = Environment.GetEnvironmentVariable("MEMOPT_LITE_DATA_DIR");
                // 兼容测试用的通用覆盖变量；Lite 专用变量优先。
                if (string.IsNullOrEmpty(testDir)) testDir = Environment.GetEnvironmentVariable("MEMOPT_DATA_DIR");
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
                    if (FestivalConfig.TryParse(key, value, s.Festival)) continue;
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
                    else if (key.Equals("Language", StringComparison.OrdinalIgnoreCase))
                    {
                        // 旧配置没有该项时保持默认 zh-CN；未知语言同样回退到 zh-CN。
                        s.Language = LiteLoc.Normalize(value);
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
                sb.AppendLine("Language=" + LiteLoc.Normalize(Language));
                foreach (string line in FestivalConfig.Lines(Festival)) sb.AppendLine(line);
                File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }
    }
}
