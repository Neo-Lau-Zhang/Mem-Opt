// 自定义优化预设与按进程的细粒度规则（保存为单行 ini 值）。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MemOpt
{
    internal sealed class CustomPreset
    {
        public string Name = "";
        public int ThresholdPercent = 85;
        public int IntervalMinutes = 15;
        public int MinProcessMB = 20;
        public bool AdminFeatures = true;
        public bool AutoOptimize = true;
    }

    internal sealed class ProcessRule
    {
        public string Name = "";
        // exclude：始终跳过；threshold：仅按本进程阈值判断；always：只要达到本规则阈值就处理。
        public string Mode = "threshold";
        public int ThresholdMB = 20;
    }

    internal static class PresetStore
    {
        public const string ModeExclude = "exclude";
        public const string ModeThreshold = "threshold";
        public const string ModeAlways = "always";
        private static readonly char[] Separators = new char[] { ',', ';', '，', '；', '\r', '\n' };

        public static string NormalizeName(string name)
        {
            string s = (name ?? "").Trim().TrimEnd('!');
            if (s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 4);
            return s.ToLowerInvariant();
        }

        public static string CleanPresetName(string name)
        {
            string s = (name ?? "").Trim();
            s = s.Replace('|', ' ').Replace(';', ' ').Replace('=', ' ');
            return s.Trim();
        }

        public static List<CustomPreset> ParseCustom(string data)
        {
            List<CustomPreset> list = new List<CustomPreset>();
            if (string.IsNullOrEmpty(data)) return list;
            foreach (string raw in data.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] p = raw.Split('|');
                if (p.Length < 6) continue;
                CustomPreset cp = new CustomPreset();
                cp.Name = CleanPresetName(p[0]);
                if (cp.Name.Length == 0) continue;
                int v;
                if (int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) cp.ThresholdPercent = Clamp(v, 50, 99);
                if (int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) cp.IntervalMinutes = Clamp(v, 1, 240);
                if (int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out v)) cp.MinProcessMB = Clamp(v, 1, 2048);
                bool b;
                if (bool.TryParse(p[4], out b)) cp.AdminFeatures = b;
                if (bool.TryParse(p[5], out b)) cp.AutoOptimize = b;
                bool exists = false;
                foreach (CustomPreset e in list) if (string.Equals(e.Name, cp.Name, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                if (!exists) list.Add(cp);
            }
            return list;
        }

        public static string FormatCustom(IEnumerable<CustomPreset> presets)
        {
            StringBuilder sb = new StringBuilder();
            foreach (CustomPreset p in presets)
            {
                string name = CleanPresetName(p.Name);
                if (name.Length == 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(name).Append('|')
                  .Append(Clamp(p.ThresholdPercent, 50, 99).ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(Clamp(p.IntervalMinutes, 1, 240).ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(Clamp(p.MinProcessMB, 1, 2048).ToString(CultureInfo.InvariantCulture)).Append('|')
                  .Append(p.AdminFeatures.ToString()).Append('|')
                  .Append(p.AutoOptimize.ToString());
            }
            return sb.ToString();
        }

        public static List<ProcessRule> ParseRules(string data)
        {
            List<string> errors;
            return ParseRules(data, out errors);
        }

        public static List<ProcessRule> ParseRules(string data, out List<string> errors)
        {
            errors = new List<string>();
            List<ProcessRule> list = new List<ProcessRule>();
            if (string.IsNullOrEmpty(data)) return list;
            string[] lines = data.Split(new char[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] p = line.Split('|');
                if (p.Length < 2)
                {
                    errors.Add(line);
                    continue;
                }
                string name = NormalizeName(p[0]);
                if (name.Length == 0)
                {
                    errors.Add(line);
                    continue;
                }
                string mode = p[1].Trim().ToLowerInvariant();
                if (mode == "排除" || mode == "excluded") mode = ModeExclude;
                else if (mode == "阈值" || mode == "limit") mode = ModeThreshold;
                else if (mode == "始终" || mode == "force") mode = ModeAlways;
                if (mode != ModeExclude && mode != ModeThreshold && mode != ModeAlways)
                {
                    errors.Add(line);
                    continue;
                }
                int mb = 0;
                if (p.Length >= 3) int.TryParse(p[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out mb);
                if (mode != ModeExclude)
                {
                    if (mb <= 0)
                    {
                        mb = 20;
                    }
                    else if (mb > 4096)
                    {
                        mb = 4096;
                    }
                }
                else mb = 0;
                bool merged = false;
                foreach (ProcessRule r in list)
                {
                    if (r.Name == name)
                    {
                        r.Mode = mode;
                        r.ThresholdMB = mb;
                        merged = true;
                        break;
                    }
                }
                if (!merged) list.Add(new ProcessRule { Name = name, Mode = mode, ThresholdMB = mb });
            }
            return list;
        }

        public static string FormatRules(IEnumerable<ProcessRule> rules)
        {
            StringBuilder sb = new StringBuilder();
            foreach (ProcessRule r in rules)
            {
                string name = NormalizeName(r.Name);
                if (name.Length == 0) continue;
                if (sb.Length > 0) sb.Append(';');
                sb.Append(name).Append('|').Append(r.Mode).Append('|').Append(Clamp(r.ThresholdMB, 0, 4096).ToString(CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        public static string ModeLabel(string mode)
        {
            if (mode == ModeExclude) return Loc.T("排除");
            if (mode == ModeAlways) return Loc.T("始终按阈值");
            return Loc.T("单独阈值");
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }
    }
}
