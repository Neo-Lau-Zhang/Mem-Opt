// 所有持久化配置集中在这里管理：加载、保存以及数值范围约束。
// 配置文件固定为程序所在目录下的 MemOptSetting.ini；程序启动时读取同一目录下的这个文件。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using MemOpt.Shared;

namespace MemOpt
{
    internal enum OptimizationPreset
    {
        Balanced = 0,
        Gaming = 1,
        Work = 2,
        LowMemory = 3
    }

    internal enum NotificationPolicy
    {
        Off = 0,
        ErrorsOnly = 1,
        Important = 2,
        All = 3
    }

    internal sealed class Settings
    {
        public const string DefaultUpdateRepoUrl = "https://github.com/Neo-Lau-Zhang/Mem-Opt/releases";

        public bool AutoOptimize = true;
        public int ThresholdPercent = 85;
        public int IntervalMinutes = 15;
        public int MinProcessMB = 20;
        public bool AdminFeatures = true;
        // StartupInitialized 表示是否已完成首次开机启动注册，避免每次启动都重复尝试。
        public bool StartupInitialized = false;
        public long LastOptimizeUtcTicks = 0;
        // 界面颜色主题：Light 浅色、Dark 深色。
        public UiTheme Theme = UiTheme.Light;
        // 磨砂玻璃材质开关：独立于深浅色，可与任意主题组合。
        public bool GlassEnabled = true;
        // 内存进度条外观：柔和四段渐变 / 四段纯色 / 经典单色。
        public BarStyle BarStyle = BarStyle.PastelGradient;
        // 内存进度条数值变化时是否使用平滑过渡动画。
        public bool SmoothBarAnimation = true;
        // 磨砂玻璃材质的可调参数（仅 GlassEnabled 为 True 时生效）。
        // 窗口透明度百分比：0 为完全不透明，上限 30 避免界面难以辨认。
        public int TransparencyPercent = 5;
        // 磨砂程度（模糊度）：0 接近清澈玻璃，100 雾面最明显。
        public int FrostLevel = 45;
        // 光晕大小百分比：20..200，100 为默认大小。
        public int GlowSizePercent = 100;
        // 光晕强度百分比：0..200，100 为默认强度，0 关闭光晕。
        public int GlowStrengthPercent = 100;
        // P0/P1/P2 功能配置。
        public OptimizationPreset Preset = OptimizationPreset.Balanced;
        public string Exclusions = "";
        public bool AutoPaused = false;
        public bool GuardIdleEnabled = true;
        public int GuardIdleSeconds = 60;
        public bool GuardFullscreenEnabled = true;
        public bool ScheduleDailyEnabled = false;
        public int ScheduleDailyMinute = 180; // 03:00
        public bool ScheduleOnLock = false;
        public bool ScheduleOnWake = false;
        public bool LowMemoryEnabled = false;
        public int LowMemoryThresholdPercent = 90;
        public int LowMemorySustainSeconds = 60;
        public int LowMemoryCooldownMinutes = 30;
        public long LastLowMemoryUtcTicks = 0;
        public NotificationPolicy NotifyPolicy = NotificationPolicy.Important;
        public int NotifyThresholdMB = 128;
        public bool UpdateCheckOnStartup = false;
        public string UpdateRepoUrl = DefaultUpdateRepoUrl;
        public bool FollowHighContrast = true;
        // 界面语言：zh-CN / en-US。
        public string Language = "zh-CN";
        // 全局快捷键。
        public bool HotkeysEnabled = true;
        public string HotkeyOptimize = "Ctrl+Alt+O";
        public string HotkeyPause = "Ctrl+Alt+P";
        // 夜间免打扰时段（分钟，0..1439，本地时间，可跨午夜）。
        public bool QuietHoursEnabled = false;
        public int QuietStartMinute = 23 * 60;
        public int QuietEndMinute = 7 * 60;
        // 自动优化时跳过当前前台进程。
        public bool ForegroundProtectionEnabled = true;
        // 每行/分号分隔：进程名|模式(exclude/threshold/always)|阈值MB。
        public string ProcessRules = "";
        // 自定义预设：名称|阈值|间隔|最小工作集|管理员清理|自动优化，分号分隔。
        public string CustomPresets = "";
        public string ActiveCustomPreset = "";
        public FestivalOptions Festival = new FestivalOptions();

        /// <summary>配置文件完整路径：默认位于 MemOpt.exe 同目录，测试时可用 MEMOPT_DATA_DIR 覆盖目录。</summary>
        public static string FilePath
        {
            get
            {
                string dir = Environment.GetEnvironmentVariable("MEMOPT_DATA_DIR");
                if (string.IsNullOrEmpty(dir))
                {
                    // 程序所在目录（与 MemOpt.exe 同级）。
                    dir = AppDomain.CurrentDomain.BaseDirectory;
                }
                else
                {
                    Directory.CreateDirectory(dir);
                }
                return Path.Combine(dir, "MemOptSetting.ini");
            }
        }

        // 旧版本保存在 %APPDATA%\MemOpt\settings.ini；新文件不存在时读取一次并迁移到新位置。
        private static string LegacyFilePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MemOpt", "settings.ini");
            }
        }

        public DateTime LastOptimizeUtc
        {
            get
            {
                if (LastOptimizeUtcTicks <= 0) return DateTime.MinValue;
                try
                {
                    return new DateTime(LastOptimizeUtcTicks, DateTimeKind.Utc);
                }
                catch
                {
                    return DateTime.MinValue;
                }
            }
            set
            {
                LastOptimizeUtcTicks = value.Kind == DateTimeKind.Utc ? value.Ticks : value.ToUniversalTime().Ticks;
            }
        }

        public DateTime LastLowMemoryUtc
        {
            get
            {
                if (LastLowMemoryUtcTicks <= 0) return DateTime.MinValue;
                try { return new DateTime(LastLowMemoryUtcTicks, DateTimeKind.Utc); }
                catch { return DateTime.MinValue; }
            }
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            try
            {
                string path = FilePath;
                if (File.Exists(path))
                {
                    ApplyFile(s, path, false);
                    return s;
                }

                // 新配置不存在：尝试读取旧版配置并立即写入同目录的 MemOptSetting.ini。
                string legacy = LegacyFilePath;
                if (File.Exists(legacy))
                {
                    ApplyFile(s, legacy, true);
                    s.Save();
                }
            }
            catch
            {
                // 配置损坏或不可读时使用默认值
            }
            return s;
        }

        private static void ApplyFile(Settings s, string path, bool legacy)
        {
            bool sawGlass = false;
            bool sawTheme = false;
            bool oldThemeWasFrosted = false;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                int idx = line.IndexOf('=');
                if (idx <= 0) continue;
                string key = line.Substring(0, idx).Trim();
                string val = line.Substring(idx + 1).Trim();
                bool b;
                int i;
                long l;
                if (FestivalConfig.TryParse(key, val, s.Festival)) continue;
                switch (key)
                {
                    case "AutoOptimize":
                        if (bool.TryParse(val, out b)) s.AutoOptimize = b;
                        break;
                    case "ThresholdPercent":
                        if (int.TryParse(val, out i)) s.ThresholdPercent = Clamp(i, 50, 99);
                        break;
                    case "IntervalMinutes":
                        if (int.TryParse(val, out i)) s.IntervalMinutes = Clamp(i, 1, 240);
                        break;
                    case "MinProcessMB":
                        if (int.TryParse(val, out i)) s.MinProcessMB = Clamp(i, 1, 2048);
                        break;
                    case "AdminFeatures":
                        if (bool.TryParse(val, out b)) s.AdminFeatures = b;
                        break;
                    case "StartupInitialized":
                        if (bool.TryParse(val, out b)) s.StartupInitialized = b;
                        break;
                    case "LastOptimizeUtcTicks":
                        if (long.TryParse(val, out l)) s.LastOptimizeUtcTicks = l;
                        break;
                    case "Theme":
                    {
                        sawTheme = true;
                        // 旧版本把 Frosted 当成第三种主题，迁移为“浅色 + 磨砂玻璃”。
                        if (string.Equals(val, "Frosted", StringComparison.OrdinalIgnoreCase))
                        {
                            s.Theme = UiTheme.Light;
                            s.GlassEnabled = true;
                            oldThemeWasFrosted = true;
                        }
                        else
                        {
                            UiTheme t;
                            if (Enum.TryParse<UiTheme>(val, true, out t) && Enum.IsDefined(typeof(UiTheme), t))
                            {
                                s.Theme = t;
                                oldThemeWasFrosted = false;
                            }
                        }
                        break;
                    }
                    case "GlassEnabled":
                    {
                        sawGlass = true;
                        if (bool.TryParse(val, out b)) s.GlassEnabled = b;
                        break;
                    }
                    case "BarStyle":
                    {
                        BarStyle bs;
                        if (Enum.TryParse<BarStyle>(val, true, out bs) && Enum.IsDefined(typeof(BarStyle), bs)) s.BarStyle = bs;
                        break;
                    }
                    case "TransparencyPercent":
                        if (int.TryParse(val, out i)) s.TransparencyPercent = Clamp(i, 0, 30);
                        break;
                    case "SmoothBarAnimation":
                        if (bool.TryParse(val, out b)) s.SmoothBarAnimation = b;
                        break;
                    case "FrostLevel":
                        if (int.TryParse(val, out i)) s.FrostLevel = Clamp(i, 0, 100);
                        break;
                    case "GlowSizePercent":
                        if (int.TryParse(val, out i)) s.GlowSizePercent = Clamp(i, 20, 200);
                        break;
                    case "GlowStrengthPercent":
                        if (int.TryParse(val, out i)) s.GlowStrengthPercent = Clamp(i, 0, 200);
                        break;
                    case "Preset":
                    {
                        OptimizationPreset p;
                        if (Enum.TryParse<OptimizationPreset>(val, true, out p) && Enum.IsDefined(typeof(OptimizationPreset), p)) s.Preset = p;
                        break;
                    }
                    case "Exclusions":
                        s.Exclusions = string.Join(";", MemoryOptimizer.ParseExclusions(val));
                        break;
                    case "AutoPaused":
                        if (bool.TryParse(val, out b)) s.AutoPaused = b;
                        break;
                    case "GuardIdleEnabled":
                        if (bool.TryParse(val, out b)) s.GuardIdleEnabled = b;
                        break;
                    case "GuardIdleSeconds":
                        if (int.TryParse(val, out i)) s.GuardIdleSeconds = Clamp(i, 0, 86400);
                        break;
                    case "GuardFullscreenEnabled":
                        if (bool.TryParse(val, out b)) s.GuardFullscreenEnabled = b;
                        break;
                    case "ScheduleDailyEnabled":
                        if (bool.TryParse(val, out b)) s.ScheduleDailyEnabled = b;
                        break;
                    case "ScheduleDailyMinute":
                        if (int.TryParse(val, out i)) s.ScheduleDailyMinute = Clamp(i, 0, 1439);
                        break;
                    case "ScheduleOnLock":
                        if (bool.TryParse(val, out b)) s.ScheduleOnLock = b;
                        break;
                    case "ScheduleOnWake":
                        if (bool.TryParse(val, out b)) s.ScheduleOnWake = b;
                        break;
                    case "LowMemoryEnabled":
                        if (bool.TryParse(val, out b)) s.LowMemoryEnabled = b;
                        break;
                    case "LowMemoryThresholdPercent":
                        if (int.TryParse(val, out i)) s.LowMemoryThresholdPercent = Clamp(i, 50, 99);
                        break;
                    case "LowMemorySustainSeconds":
                        if (int.TryParse(val, out i)) s.LowMemorySustainSeconds = Clamp(i, 5, 3600);
                        break;
                    case "LowMemoryCooldownMinutes":
                        if (int.TryParse(val, out i)) s.LowMemoryCooldownMinutes = Clamp(i, 1, 1440);
                        break;
                    case "LastLowMemoryUtcTicks":
                        if (long.TryParse(val, out l)) s.LastLowMemoryUtcTicks = l;
                        break;
                    case "NotifyPolicy":
                    {
                        NotificationPolicy np;
                        if (Enum.TryParse<NotificationPolicy>(val, true, out np) && Enum.IsDefined(typeof(NotificationPolicy), np)) s.NotifyPolicy = np;
                        break;
                    }
                    case "NotifyThresholdMB":
                        if (int.TryParse(val, out i)) s.NotifyThresholdMB = Clamp(i, 1, 102400);
                        break;
                    case "UpdateCheckOnStartup":
                        if (bool.TryParse(val, out b)) s.UpdateCheckOnStartup = b;
                        break;
                    case "UpdateRepoUrl":
                        {
                            string repo = (val ?? "").Trim();
                            s.UpdateRepoUrl = repo.Length > 0 ? repo : DefaultUpdateRepoUrl;
                        }
                        break;
                    case "FollowHighContrast":
                        if (bool.TryParse(val, out b)) s.FollowHighContrast = b;
                        break;
                    case "Language":
                        if (string.Equals(val, "en-US", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "en", StringComparison.OrdinalIgnoreCase)) s.Language = "en-US";
                        else if (string.Equals(val, "zh-CN", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "zh", StringComparison.OrdinalIgnoreCase)) s.Language = "zh-CN";
                        break;
                    case "HotkeysEnabled":
                        if (bool.TryParse(val, out b)) s.HotkeysEnabled = b;
                        break;
                    case "HotkeyOptimize":
                        s.HotkeyOptimize = (val ?? "").Trim();
                        break;
                    case "HotkeyPause":
                        s.HotkeyPause = (val ?? "").Trim();
                        break;
                    case "QuietHoursEnabled":
                        if (bool.TryParse(val, out b)) s.QuietHoursEnabled = b;
                        break;
                    case "QuietStartMinute":
                        if (int.TryParse(val, out i)) s.QuietStartMinute = Clamp(i, 0, 1439);
                        break;
                    case "QuietEndMinute":
                        if (int.TryParse(val, out i)) s.QuietEndMinute = Clamp(i, 0, 1439);
                        break;
                    case "ForegroundProtectionEnabled":
                        if (bool.TryParse(val, out b)) s.ForegroundProtectionEnabled = b;
                        break;
                    case "ProcessRules":
                        s.ProcessRules = PresetStore.FormatRules(PresetStore.ParseRules(val));
                        break;
                    case "CustomPresets":
                        s.CustomPresets = PresetStore.FormatCustom(PresetStore.ParseCustom(val));
                        break;
                    case "ActiveCustomPreset":
                        s.ActiveCustomPreset = PresetStore.CleanPresetName(val);
                        break;
                }
            }

            // 旧文件里如果选择了浅色或深色，说明当时没有开启磨砂玻璃；保持原来的外观。
            if (legacy && sawTheme && !sawGlass && !oldThemeWasFrosted)
            {
                s.GlassEnabled = false;
            }
        }

        public void Save()
        {
            try
            {
                List<string> lines = new List<string>
                {
                    "AutoOptimize=" + AutoOptimize.ToString(),
                    "ThresholdPercent=" + ThresholdPercent.ToString(CultureInfo.InvariantCulture),
                    "IntervalMinutes=" + IntervalMinutes.ToString(CultureInfo.InvariantCulture),
                    "MinProcessMB=" + MinProcessMB.ToString(CultureInfo.InvariantCulture),
                    "AdminFeatures=" + AdminFeatures.ToString(),
                    "StartupInitialized=" + StartupInitialized.ToString(),
                    "LastOptimizeUtcTicks=" + LastOptimizeUtcTicks.ToString(CultureInfo.InvariantCulture),
                    "Theme=" + Theme.ToString(),
                    "GlassEnabled=" + GlassEnabled.ToString(),
                    "BarStyle=" + BarStyle.ToString(),
                    "SmoothBarAnimation=" + SmoothBarAnimation.ToString(),
                    "TransparencyPercent=" + TransparencyPercent.ToString(CultureInfo.InvariantCulture),
                    "FrostLevel=" + FrostLevel.ToString(CultureInfo.InvariantCulture),
                    "GlowSizePercent=" + GlowSizePercent.ToString(CultureInfo.InvariantCulture),
                    "GlowStrengthPercent=" + GlowStrengthPercent.ToString(CultureInfo.InvariantCulture),
                    "Preset=" + Preset.ToString(),
                    "Exclusions=" + Exclusions,
                    "AutoPaused=" + AutoPaused.ToString(),
                    "GuardIdleEnabled=" + GuardIdleEnabled.ToString(),
                    "GuardIdleSeconds=" + GuardIdleSeconds.ToString(CultureInfo.InvariantCulture),
                    "GuardFullscreenEnabled=" + GuardFullscreenEnabled.ToString(),
                    "ScheduleDailyEnabled=" + ScheduleDailyEnabled.ToString(),
                    "ScheduleDailyMinute=" + ScheduleDailyMinute.ToString(CultureInfo.InvariantCulture),
                    "ScheduleOnLock=" + ScheduleOnLock.ToString(),
                    "ScheduleOnWake=" + ScheduleOnWake.ToString(),
                    "LowMemoryEnabled=" + LowMemoryEnabled.ToString(),
                    "LowMemoryThresholdPercent=" + LowMemoryThresholdPercent.ToString(CultureInfo.InvariantCulture),
                    "LowMemorySustainSeconds=" + LowMemorySustainSeconds.ToString(CultureInfo.InvariantCulture),
                    "LowMemoryCooldownMinutes=" + LowMemoryCooldownMinutes.ToString(CultureInfo.InvariantCulture),
                    "LastLowMemoryUtcTicks=" + LastLowMemoryUtcTicks.ToString(CultureInfo.InvariantCulture),
                    "NotifyPolicy=" + NotifyPolicy.ToString(),
                    "NotifyThresholdMB=" + NotifyThresholdMB.ToString(CultureInfo.InvariantCulture),
                    "UpdateCheckOnStartup=" + UpdateCheckOnStartup.ToString(),
                    "UpdateRepoUrl=" + (UpdateRepoUrl ?? ""),
                    "FollowHighContrast=" + FollowHighContrast.ToString(),
                    "Language=" + (Language ?? "zh-CN"),
                    "HotkeysEnabled=" + HotkeysEnabled.ToString(),
                    "HotkeyOptimize=" + (HotkeyOptimize ?? ""),
                    "HotkeyPause=" + (HotkeyPause ?? ""),
                    "QuietHoursEnabled=" + QuietHoursEnabled.ToString(),
                    "QuietStartMinute=" + QuietStartMinute.ToString(CultureInfo.InvariantCulture),
                    "QuietEndMinute=" + QuietEndMinute.ToString(CultureInfo.InvariantCulture),
                    "ForegroundProtectionEnabled=" + ForegroundProtectionEnabled.ToString(),
                    "ProcessRules=" + (ProcessRules ?? ""),
                    "CustomPresets=" + (CustomPresets ?? ""),
                    "ActiveCustomPreset=" + (ActiveCustomPreset ?? "")
                };
                lines.AddRange(FestivalConfig.Lines(Festival));
                File.WriteAllLines(FilePath, lines.ToArray());
            }
            catch
            {
                // 写入失败不影响运行
            }
        }

        private static int Clamp(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        // 预设只调整自动优化策略，不覆盖主题、磨砂外观与用户自定义排除列表。
        public void ApplyPreset(OptimizationPreset preset)
        {
            Preset = preset;
            ActiveCustomPreset = "";
            switch (preset)
            {
                case OptimizationPreset.Gaming:
                    ThresholdPercent = 80;
                    IntervalMinutes = 10;
                    MinProcessMB = 25;
                    AdminFeatures = true;
                    break;
                case OptimizationPreset.Work:
                    ThresholdPercent = 88;
                    IntervalMinutes = 20;
                    MinProcessMB = 20;
                    AdminFeatures = false;
                    break;
                case OptimizationPreset.LowMemory:
                    ThresholdPercent = 75;
                    IntervalMinutes = 5;
                    MinProcessMB = 10;
                    AdminFeatures = true;
                    break;
                default:
                    Preset = OptimizationPreset.Balanced;
                    ThresholdPercent = 85;
                    IntervalMinutes = 15;
                    MinProcessMB = 20;
                    AdminFeatures = true;
                    break;
            }
        }

        public void ApplyCustomPreset(CustomPreset p)
        {
            if (p == null) return;
            ActiveCustomPreset = p.Name;
            ThresholdPercent = Clamp(p.ThresholdPercent, 50, 99);
            IntervalMinutes = Clamp(p.IntervalMinutes, 1, 240);
            MinProcessMB = Clamp(p.MinProcessMB, 1, 2048);
            AdminFeatures = p.AdminFeatures;
            AutoOptimize = p.AutoOptimize;
        }

        public CustomPreset ToCustomPreset(string name)
        {
            return new CustomPreset
            {
                Name = PresetStore.CleanPresetName(name),
                ThresholdPercent = ThresholdPercent,
                IntervalMinutes = IntervalMinutes,
                MinProcessMB = MinProcessMB,
                AdminFeatures = AdminFeatures,
                AutoOptimize = AutoOptimize
            };
        }

        public static string PresetLabel(OptimizationPreset preset)
        {
            switch (preset)
            {
                case OptimizationPreset.Gaming: return Loc.T("游戏");
                case OptimizationPreset.Work: return Loc.T("办公");
                case OptimizationPreset.LowMemory: return Loc.T("低内存");
                default: return Loc.T("均衡");
            }
        }
    }
}
