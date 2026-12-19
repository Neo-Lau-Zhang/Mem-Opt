using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MemOpt
{
    internal sealed class HistoryEntry
    {
        public DateTime TimeUtc;
        public double UsedPercentBefore;
        public long FreedBytes;
        public int ProcessCount;
        public int FailedCount;
        public double DurationMs;
        public OptimizationTrigger Trigger;
        public string Error = "";

        public DateTime LocalTime
        {
            get { return TimeUtc.Kind == DateTimeKind.Utc ? TimeUtc.ToLocalTime() : TimeUtc; }
        }

        public static string TriggerLabel(OptimizationTrigger t)
        {
            switch (t)
            {
                case OptimizationTrigger.ThresholdAuto: return "阈值自动";
                case OptimizationTrigger.DailySchedule: return "每日计划";
                case OptimizationTrigger.LockSchedule: return "锁屏触发";
                case OptimizationTrigger.WakeSchedule: return "唤醒触发";
                case OptimizationTrigger.LowMemory: return "持续低内存";
                default: return "手动";
            }
        }
    }

    // 轻量级 TSV 历史记录：无需数据库，追加写入、启动时读回；只记录与优化有关的数值，不含进程参数或用户名路径。
    internal static class HistoryStore
    {
        private const int MaxEntries = 5000;

        public static string FilePath
        {
            get { return Path.Combine(Path.GetDirectoryName(Settings.FilePath), "MemOptHistory.tsv"); }
        }

        public static HistoryEntry FromResult(OptimizationResult r)
        {
            HistoryEntry e = new HistoryEntry();
            e.TimeUtc = r.Time.ToUniversalTime();
            e.UsedPercentBefore = r.UsedPercentBefore;
            e.FreedBytes = r.FreedBytes;
            e.ProcessCount = r.ProcessCount;
            e.FailedCount = r.FailedCount;
            e.DurationMs = r.DurationMs;
            e.Trigger = r.Trigger;
            e.Error = r.Error ?? "";
            return e;
        }

        private static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\t", " ").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        public static void Append(HistoryEntry e)
        {
            try
            {
                string line = string.Join("\t", new string[]
                {
                    e.TimeUtc.Ticks.ToString(CultureInfo.InvariantCulture),
                    e.UsedPercentBefore.ToString("0.0", CultureInfo.InvariantCulture),
                    e.FreedBytes.ToString(CultureInfo.InvariantCulture),
                    e.ProcessCount.ToString(CultureInfo.InvariantCulture),
                    e.FailedCount.ToString(CultureInfo.InvariantCulture),
                    e.DurationMs.ToString("0", CultureInfo.InvariantCulture),
                    ((int)e.Trigger).ToString(CultureInfo.InvariantCulture),
                    Clean(e.Error)
                });
                File.AppendAllText(FilePath, line + Environment.NewLine, Encoding.UTF8);
            }
            catch
            {
                // 历史写入失败不应影响优化主流程。
            }
        }

        public static List<HistoryEntry> Load()
        {
            List<HistoryEntry> list = new List<HistoryEntry>();
            try
            {
                if (!File.Exists(FilePath)) return list;
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                int start = Math.Max(0, lines.Length - MaxEntries);
                for (int i = start; i < lines.Length; i++)
                {
                    HistoryEntry e = Parse(lines[i]);
                    if (e != null) list.Add(e);
                }
            }
            catch { }
            return list;
        }

        private static HistoryEntry Parse(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            string[] p = line.Split('\t');
            if (p.Length < 7) return null;
            try
            {
                HistoryEntry e = new HistoryEntry();
                long ticks = 0;
                if (!long.TryParse(p[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out ticks)) return null;
                if (ticks <= 0) return null;
                e.TimeUtc = new DateTime(ticks, DateTimeKind.Utc);
                double d;
                long l;
                int n;
                if (!double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return null;
                e.UsedPercentBefore = d;
                if (!long.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) return null;
                e.FreedBytes = l;
                if (!int.TryParse(p[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return null;
                e.ProcessCount = n;
                if (!int.TryParse(p[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return null;
                e.FailedCount = n;
                if (!double.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return null;
                e.DurationMs = d;
                if (!int.TryParse(p[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return null;
                e.Trigger = (OptimizationTrigger)n;
                e.Error = p.Length > 7 ? p[7] : "";
                return e;
            }
            catch
            {
                return null;
            }
        }

        public static void Clear()
        {
            try
            {
                if (File.Exists(FilePath)) File.Delete(FilePath);
            }
            catch { }
        }

        public static void ExportCsv(string path, IList<HistoryEntry> entries)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("time_local,trigger,used_percent_before,freed_bytes,processed,failed,duration_ms,error");
            for (int i = 0; i < entries.Count; i++)
            {
                HistoryEntry e = entries[i];
                sb.Append(e.LocalTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(HistoryEntry.TriggerLabel(e.Trigger));
                sb.Append(',');
                sb.Append(e.UsedPercentBefore.ToString("0.0", CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(e.FreedBytes.ToString(CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(e.ProcessCount.ToString(CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(e.FailedCount.ToString(CultureInfo.InvariantCulture));
                sb.Append(',');
                sb.Append(e.DurationMs.ToString("0", CultureInfo.InvariantCulture));
                sb.Append(",");
                string err = Clean(e.Error).Replace("\"", "\"\"");
                sb.Append("\"").Append(err).Append("\"");
                sb.AppendLine();
            }
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
        }
    }
}
