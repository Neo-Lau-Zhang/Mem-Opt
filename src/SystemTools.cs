using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace MemOpt
{
    // 自动优化前的安全判断：用户活动、全屏游戏、演示模式和自动优化开关。
    internal static class SystemGuard
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);
        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);

        public static int ForegroundProcessId()
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero) return 0;
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                return pid > int.MaxValue ? 0 : (int)pid;
            }
            catch
            {
                return 0;
            }
        }

        public static bool IsQuietHours(Settings s)
        {
            return IsQuietHours(s, DateTime.Now);
        }

        // 夜间免打扰：开始与结束相同视为未设置时段；支持跨午夜（例如 23:00–07:00）。
        public static bool IsQuietHours(Settings s, DateTime now)
        {
            if (s == null || !s.QuietHoursEnabled) return false;
            int start = s.QuietStartMinute;
            int end = s.QuietEndMinute;
            if (start == end) return false;
            int minute = now.Hour * 60 + now.Minute;
            if (start < end) return minute >= start && minute < end;
            return minute >= start || minute < end;
        }

        public static int IdleSeconds()
        {
            try
            {
                LASTINPUTINFO li = new LASTINPUTINFO();
                li.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (!GetLastInputInfo(ref li)) return 0;
                uint now = unchecked((uint)Environment.TickCount);
                uint idleMs = unchecked(now - li.dwTime);
                return (int)(idleMs / 1000u);
            }
            catch
            {
                return 0;
            }
        }

        public static bool IsFullscreenAppActive()
        {
            try
            {
                int state;
                if (SHQueryUserNotificationState(out state) == 0)
                {
                    // 2=忙碌，3=Direct3D 全屏，4=演示模式。
                    if (state == 2 || state == 3 || state == 4) return true;
                }
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero) return false;
                RECT r;
                if (!GetWindowRect(h, out r)) return false;
                Screen s = Screen.FromHandle(h);
                if (s == null) return false;
                return r.Left <= s.Bounds.Left && r.Top <= s.Bounds.Top
                    && r.Right >= s.Bounds.Right && r.Bottom >= s.Bounds.Bottom
                    && (r.Right - r.Left) >= s.Bounds.Width && (r.Bottom - r.Top) >= s.Bounds.Height;
            }
            catch
            {
                return false;
            }
        }

        // 返回 null 表示允许自动优化，否则返回面向用户的延迟原因。
        public static string AutoBlockReason(Settings s)
        {
            if (s == null) return null;
            if (s.AutoPaused) return "自动优化已暂停";
            if (s.GuardFullscreenEnabled && IsFullscreenAppActive()) return "全屏应用/游戏/演示进行中";
            if (IsQuietHours(s)) return "当前处于夜间免打扰时段";
            if (s.GuardIdleEnabled && s.GuardIdleSeconds > 0 && IdleSeconds() < s.GuardIdleSeconds)
            {
                return "用户正在操作，空闲 " + s.GuardIdleSeconds.ToString() + " 秒后再试";
            }
            return null;
        }
    }

    internal sealed class DiagItem
    {
        public string Name = "";
        public bool Ok;
        public string Detail = "";
    }

    internal static class MemoryAdvisor
    {
        public static string Recommend(Settings s, out int threshold, out int interval, out int minMb)
        {
            MemStatus st = MemoryOptimizer.GetStatus();
            double gb = st.TotalBytes / 1073741824.0;
            if (gb <= 8.5)
            {
                threshold = 80; interval = 10; minMb = 10;
            }
            else if (gb <= 18.0)
            {
                threshold = 85; interval = 15; minMb = 20;
            }
            else
            {
                threshold = 90; interval = 20; minMb = 25;
            }
            return Loc.Fmt("检测到物理内存约 {0} GB，建议阈值 {1}%、间隔 {2} 分钟、最小工作集 {3} MB。",
                gb.ToString("0.0"), threshold, interval, minMb);
        }

        // 应用推荐值：只调整优化策略参数，保留外观、排除列表、时间计划等用户设置。
        public static string ApplyRecommended(Settings s)
        {
            int threshold, interval, minMb;
            string msg = Recommend(s, out threshold, out interval, out minMb);
            s.ThresholdPercent = threshold;
            s.IntervalMinutes = interval;
            s.MinProcessMB = minMb;
            s.Preset = OptimizationPreset.Balanced;
            return msg;
        }
    }

    internal static class Diagnostics
    {
        public static List<DiagItem> SelfTest(Settings s)
        {
            List<DiagItem> items = new List<DiagItem>();
            Add(items, Loc.T("Windows 版本"), true, Environment.OSVersion.VersionString);
            Add(items, Loc.T("管理员权限"), MemoryOptimizer.IsAdministrator(), MemoryOptimizer.IsAdministrator() ? Loc.T("已提升，可清理系统缓存/待机列表") : Loc.T("标准权限，仅优化进程工作集"));
            MemStatus st = MemoryOptimizer.GetStatus();
            Add(items, Loc.T("内存查询 API"), st.TotalBytes > 0, st.TotalBytes > 0
                ? Loc.Fmt("总内存 {0}，当前占用 {1}%", MemoryOptimizer.FormatSize((long)st.TotalBytes), st.UsedPercent.ToString("0.0"))
                : Loc.T("GlobalMemoryStatusEx 返回无效数据"));
            string cfg = Settings.FilePath;
            bool cfgExists = File.Exists(cfg);
            Add(items, Loc.T("配置文件"), cfgExists, cfg + (cfgExists ? "" : Loc.T("（尚未写入，点击修复可创建）")));
            bool writable = false;
            try
            {
                string probe = Path.Combine(Path.GetDirectoryName(cfg), ".memopt-probe-" + Guid.NewGuid().ToString("N") + ".tmp");
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                writable = true;
            }
            catch { }
            Add(items, Loc.T("数据目录可写"), writable, Path.GetDirectoryName(cfg));
            int valid = 0;
            try
            {
                string[] lines = File.Exists(cfg) ? File.ReadAllLines(cfg) : new string[0];
                for (int i = 0; i < lines.Length; i++)
                {
                    string l = lines[i].Trim();
                    if (l.Length == 0 || l.StartsWith("#") || l.StartsWith(";")) continue;
                    int idx = l.IndexOf('=');
                    if (idx > 0) valid++;
                }
            }
            catch { }
            Add(items, Loc.T("配置格式"), cfgExists ? valid > 0 : true,
                cfgExists ? Loc.Fmt("已读取 {0} 个有效配置项", valid) : Loc.T("无配置时使用默认值"));
            bool scopeOk = s.ThresholdPercent >= 50 && s.ThresholdPercent <= 99 && s.IntervalMinutes >= 1 && s.IntervalMinutes <= 240
                && s.MinProcessMB >= 1 && s.MinProcessMB <= 2048 && s.TransparencyPercent >= 0 && s.TransparencyPercent <= 30
                && s.LowMemoryThresholdPercent >= 50 && s.LowMemoryThresholdPercent <= 99;
            Add(items, Loc.T("参数范围"), scopeOk, scopeOk ? Loc.T("阈值/间隔/排除等参数在安全范围内") : Loc.T("存在越界参数，点击修复可自动校正"));
            bool startup = false;
            string startupDetail = "";
            try
            {
                startup = StartupManager.IsEnabled();
                startupDetail = startup ? Loc.T("计划任务 MemOpt 已注册") : Loc.T("计划任务 MemOpt 未注册");
            }
            catch (Exception ex) { startupDetail = ex.Message; }
            Add(items, Loc.T("开机自启"), true, startupDetail);
            List<HistoryEntry> hist = HistoryStore.Load();
            Add(items, Loc.T("历史记录"), true, Loc.Fmt("{0} 条记录，文件：{1}", hist.Count, HistoryStore.FilePath));
            Add(items, Loc.T("用户活动/全屏检测"), true,
                Loc.Fmt("空闲 {0} 秒；全屏={1}", SystemGuard.IdleSeconds(), Loc.T(SystemGuard.IsFullscreenAppActive() ? "是" : "否")));
            bool icon = false;
            try { icon = Assembly.GetExecutingAssembly().GetManifestResourceInfo("MemOpt.memopt.ico") != null; } catch { }
            Add(items, Loc.T("内嵌图标资源"), icon, icon ? Loc.T("MemOpt.memopt.ico 已嵌入") : Loc.T("未找到内嵌资源，将使用 exe 关联图标兜底"));
            return items;
        }

        private static void Add(List<DiagItem> list, string name, bool ok, string detail)
        {
            DiagItem d = new DiagItem();
            d.Name = name;
            d.Ok = ok;
            d.Detail = detail ?? "";
            list.Add(d);
        }

        // 修复常见配置问题：重建缺失配置、清理非法排除项、裁剪历史坏行。不自动修改系统启动项。
        public static string Repair(Settings s)
        {
            if (s == null) return Loc.T("配置对象为空");
            s.ThresholdPercent = ClampInt(s.ThresholdPercent, 50, 99);
            s.IntervalMinutes = ClampInt(s.IntervalMinutes, 1, 240);
            s.MinProcessMB = ClampInt(s.MinProcessMB, 1, 2048);
            s.TransparencyPercent = ClampInt(s.TransparencyPercent, 0, 30);
            s.FrostLevel = ClampInt(s.FrostLevel, 0, 100);
            s.GlowSizePercent = ClampInt(s.GlowSizePercent, 20, 200);
            s.GlowStrengthPercent = ClampInt(s.GlowStrengthPercent, 0, 200);
            s.GuardIdleSeconds = ClampInt(s.GuardIdleSeconds, 0, 86400);
            s.ScheduleDailyMinute = ClampInt(s.ScheduleDailyMinute, 0, 1439);
            s.LowMemoryThresholdPercent = ClampInt(s.LowMemoryThresholdPercent, 50, 99);
            s.LowMemorySustainSeconds = ClampInt(s.LowMemorySustainSeconds, 5, 3600);
            s.LowMemoryCooldownMinutes = ClampInt(s.LowMemoryCooldownMinutes, 1, 1440);
            s.NotifyThresholdMB = ClampInt(s.NotifyThresholdMB, 1, 102400);
            s.Exclusions = string.Join(";", MemoryOptimizer.ParseExclusions(s.Exclusions));
            s.Save();
            List<HistoryEntry> good = HistoryStore.Load();
            try
            {
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < good.Count; i++)
                {
                    HistoryEntry e = good[i];
                    sb.AppendLine(string.Join("\t", new string[]
                    {
                        e.TimeUtc.Ticks.ToString(),
                        e.UsedPercentBefore.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                        e.FreedBytes.ToString(),
                        e.ProcessCount.ToString(),
                        e.FailedCount.ToString(),
                        e.DurationMs.ToString("0", System.Globalization.CultureInfo.InvariantCulture),
                        ((int)e.Trigger).ToString(),
                        (e.Error ?? "").Replace("\t", " ").Replace("\r", " ").Replace("\n", " ")
                    }));
                }
                File.WriteAllText(HistoryStore.FilePath, sb.ToString(), Encoding.UTF8);
            }
            catch { }
            return Loc.T("已重新写入配置、校正参数范围、清理非法的历史记录行。");
        }

        private static int ClampInt(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private static string ReplaceIgnoreCase(string text, string oldValue, string newValue)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(oldValue)) return text ?? "";
            StringBuilder sb = new StringBuilder();
            int pos = 0;
            while (true)
            {
                int idx = text.IndexOf(oldValue, pos, StringComparison.OrdinalIgnoreCase);
                if (idx < 0) break;
                sb.Append(text, pos, idx - pos);
                sb.Append(newValue);
                pos = idx + oldValue.Length;
            }
            sb.Append(text, pos, text.Length - pos);
            return sb.ToString();
        }

        // 诊断报告脱敏：去掉用户名主目录、程序目录和当前用户名，只保留相对信息。
        private static string Redact(string text)
        {
            string s = text ?? "";
            try
            {
                string[] paths = new string[]
                {
                    Path.GetDirectoryName(Settings.FilePath),
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)
                };
                for (int i = 0; i < paths.Length; i++)
                {
                    if (!string.IsNullOrEmpty(paths[i]))
                    {
                        s = ReplaceIgnoreCase(s, paths[i], "<已隐藏路径>");
                    }
                }
                string user = Environment.UserName;
                if (!string.IsNullOrEmpty(user)) s = ReplaceIgnoreCase(s, user, "<用户>");
            }
            catch { }
            return s;
        }

        public static string BuildReport(Settings s)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Loc.T("MemOpt 诊断报告"));
            sb.AppendLine(Loc.T("生成时间(本地): ") + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine(Loc.T("程序版本: ") + UpdateChecker.CurrentVersion);
            sb.AppendLine(Loc.T("配置文件: MemOptSetting.ini（程序目录）"));
            sb.AppendLine(Loc.T("管理员: ") + Loc.T(MemoryOptimizer.IsAdministrator() ? "是" : "否"));
            sb.AppendLine(Loc.T("自动优化: ") + Loc.T(s.AutoOptimize ? (s.AutoPaused ? "已暂停" : "开启") : "关闭"));
            sb.AppendLine(Loc.Fmt("阈值: {0}%  间隔: {1} 分钟  最小工作集: {2} MB", s.ThresholdPercent, s.IntervalMinutes, s.MinProcessMB));
            sb.AppendLine(Loc.T("排除列表: ") + (string.IsNullOrEmpty(s.Exclusions) ? Loc.T("(空)") : s.Exclusions));
            sb.AppendLine(Loc.T("通知策略: ") + s.NotifyPolicy + "  " + Loc.T("通知阈值: ") + s.NotifyThresholdMB + " MB");
            sb.AppendLine();
            List<DiagItem> items = SelfTest(s);
            for (int i = 0; i < items.Count; i++)
            {
                sb.AppendLine((items[i].Ok ? Loc.T("[通过] ") : Loc.T("[警告] ")) + items[i].Name + " - " + Redact(items[i].Detail));
            }
            sb.AppendLine();
            sb.AppendLine(Loc.T("说明: 报告不包含进程命令行、用户名、排除列表以外的路径；提交 Issue 前请自行检查是否包含敏感信息。"));
            return sb.ToString();
        }
    }

    internal static class UpdateChecker
    {
        public static string CurrentVersion
        {
            get
            {
                Version v = Assembly.GetExecutingAssembly().GetName().Version;
                return "v" + v.Major + "." + v.Minor + "." + Math.Max(0, v.Build);
            }
        }

        // 仅查询 GitHub Releases 最新 tag 并比较，不自动下载/执行。返回可展示的结果文本。
        public static string Check(string repoOrUrl)
        {
            try
            {
                string repo = (repoOrUrl ?? "").Trim();
                if (repo.Length == 0) repo = Settings.DefaultUpdateRepoUrl;
                string url = null;
                Match gh = Regex.Match(repo, @"^(?:https?://)?(?:www\.)?github\.com/([^/\s]+)/([^/\s#?]+)", RegexOptions.IgnoreCase);
                if (!gh.Success)
                    gh = Regex.Match(repo, @"^(?:https?://)?api\.github\.com/repos/([^/\s]+)/([^/\s#?]+)", RegexOptions.IgnoreCase);
                if (gh.Success)
                {
                    string owner = gh.Groups[1].Value;
                    string name = Regex.Replace(gh.Groups[2].Value, @"\.git$", "", RegexOptions.IgnoreCase);
                    url = "https://api.github.com/repos/" + owner + "/" + name + "/releases/latest";
                }
                else if (Regex.IsMatch(repo, @"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$"))
                {
                    url = "https://api.github.com/repos/" + repo + "/releases/latest";
                }
                else if (repo.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || repo.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    url = repo.TrimEnd('/');
                    if (url.EndsWith("/releases", StringComparison.OrdinalIgnoreCase)) url += "/latest";
                    else if (!url.EndsWith("/releases/latest", StringComparison.OrdinalIgnoreCase)) url += "/releases/latest";
                }
                else
                {
                    return Loc.T("未填写仓库，例如 owner/repo。");
                }
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.UserAgent = "MemOpt-" + CurrentVersion;
                req.Timeout = 8000;
                req.ReadWriteTimeout = 8000;
                try { req.Accept = "application/vnd.github+json"; } catch { }
                try { System.Net.ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; } catch { }
                string body;
                using (WebResponse resp = req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    body = sr.ReadToEnd();
                }
                Match tag = Regex.Match(body, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
                if (!tag.Success) return Loc.T("未在响应中找到 release tag。");
                string latest = tag.Groups[1].Value;
                string html = "";
                Match h = Regex.Match(body, "\"html_url\"\\s*:\\s*\"([^\"]+)\"");
                if (h.Success) html = h.Groups[1].Value;
                if (Compare(latest, CurrentVersion) > 0)
                {
                    return Loc.Fmt("发现新版本 {0}（当前 {1}）。", latest, CurrentVersion)
                        + (html.Length > 0 ? Loc.T(" 下载地址：") + html : "");
                }
                return Loc.Fmt("当前已是最新版本（最新 {0}，当前 {1}）。", latest, CurrentVersion);
            }
            catch (Exception ex)
            {
                return Loc.T("检查更新失败：") + ex.Message;
            }
        }

        private static int Compare(string a, string b)
        {
            int[] va = ParseVersion(a);
            int[] vb = ParseVersion(b);
            for (int i = 0; i < 3; i++)
            {
                if (va[i] > vb[i]) return 1;
                if (va[i] < vb[i]) return -1;
            }
            return 0;
        }

        private static int[] ParseVersion(string s)
        {
            int[] r = new int[] { 0, 0, 0 };
            if (string.IsNullOrEmpty(s)) return r;
            Match m = Regex.Match(s.Trim(), "v?(\\d+)(?:\\.(\\d+))?(?:\\.(\\d+))?");
            if (!m.Success) return r;
            for (int i = 1; i <= 3; i++)
            {
                if (m.Groups[i].Success)
                {
                    int n;
                    if (int.TryParse(m.Groups[i].Value, out n)) r[i - 1] = n;
                }
            }
            return r;
        }
    }
}
