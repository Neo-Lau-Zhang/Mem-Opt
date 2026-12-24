// 轻量级中英文本地化：界面文字以中文原文为键查找英文翻译。
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows.Forms;

namespace MemOpt
{
    internal static class Loc
    {
        private static readonly Dictionary<string, string> En = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Zh = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public static string Language { get; private set; }
        public static bool English { get; private set; }

        static Loc()
        {
            Language = "zh-CN";
            English = false;
            Build();
        }

        private static void Add(string zh, string en)
        {
            if (string.IsNullOrEmpty(zh)) return;
            En[zh] = en ?? zh;
            if (!Zh.ContainsKey(en ?? zh) || string.Equals(zh, en, StringComparison.OrdinalIgnoreCase))
            {
                Zh[en ?? zh] = zh;
            }
        }

        private static void Build()
        {
            Add("MemOpt · 内存优化", "MemOpt · Memory Optimizer");
            Add("MemOpt · 设置", "MemOpt · Settings");
            Add("MemOpt · 优化历史", "MemOpt · History & Trends");
            Add("MemOpt · 高级与维护", "MemOpt · Advanced & Maintenance");
            Add("MemOpt 已经在运行，请查看系统托盘图标。", "MemOpt is already running. Check the system tray icon.");
            Add("MemOpt 仍在后台运行", "MemOpt is still running in the background");
            Add("MemOpt 开机自启未启用", "MemOpt startup is not enabled");
            Add("MemOpt 更新", "MemOpt Update");
            Add("MemOpt 诊断报告", "MemOpt Diagnostics Report");
            Add("MemOpt 配置 (*.ini)|*.ini", "MemOpt settings (*.ini)|*.ini");
            Add("MemOpt 配置 (*.ini)|*.ini|所有文件 (*.*)|*.*", "MemOpt settings (*.ini)|*.ini|All files (*.*)|*.*");
            Add("MemOpt - 轻量、安静的后台内存优化工具", "MemOpt - A lightweight, quiet background memory optimizer");

            // 主界面
            Add("设置", "Settings");
            Add("内存占用", "Memory Usage");
            Add("物理内存实时使用率", "Real-time physical memory usage");
            Add("已用内存", "Used");
            Add("可用内存", "Available");
            Add("物理内存总量", "Total physical memory");
            Add("立即优化", "Optimize Now");
            Add("正在优化…", "Optimizing…");
            Add("上次优化", "Last optimization");
            Add("暂无记录", "No record yet");
            Add("轻量、安静的后台内存整理", "Quiet background memory care");
            Add("空闲", "Idle");
            Add("运行平稳", "Running smoothly");
            Add("占用较高", "Moderate usage");
            Add("占用偏高", "High usage");
            Add("等待数据", "Waiting for data");
            Add("关闭窗口将最小化到托盘 · 自动优化与系统选项已移至设置", "Closing hides to tray · Auto-optimize and system options moved to Settings");
            Add("隐藏到托盘", "Hide to Tray");
            Add("退出程序", "Exit");
            Add("找到的片源www", "Found video source");
            Add("赞助me!", "Sponsor me!");
            Add("优化历史与趋势", "History & Trends");
            Add("高级与维护", "Advanced & Maintenance");
            Add("优化历史与趋势…", "History & Trends…");
            Add("高级与维护…", "Advanced & Maintenance…");
            Add("自动优化已开启 · 阈值 {0}% · 最短间隔 {1} 分钟", "Auto-optimize on · Threshold {0}% · Interval {1} min");
            Add("自动优化已关闭", "Auto-optimize is off");
            Add("自动优化已开启", "Auto-optimize is on");
            Add("自动优化已暂停", "Auto-optimize is paused");
            Add("自动优化已关闭 · 可在设置中开启", "Auto-optimize off · Enable in Settings");
            Add("标准模式", "Standard");
            Add("管理员模式", "Administrator");
            Add("优化失败：", "Optimization failed: ");
            Add(" · 系统清理", " · System cleanup");
            Add(" · 释放 ", " · Freed ");
            Add(" 个进程", " processes");
            Add("处理 ", "Processed ");
            Add("{0:HH:mm} · 释放 {1}", "{0:HH:mm} · Freed {1}");
            Add("处理 {0} 个进程", "Processed {0} processes");
            Add("失败 {0} 个", "{0} failed");
            Add("自动优化已暂停 · 可在设置中恢复", "Auto-optimize paused · Resume in Settings");
            Add("上次优化\n{0:HH:mm} · 释放 {1}\n处理 {2} 个进程 · 失败 {3} 个 · {4:0} ms", "Last optimization\n{0:HH:mm} · Freed {1}\nProcessed {2} · Failed {3} · {4:0} ms");
            Add("上次优化\n{0:HH:mm} · 释放 {1} · 失败 {2} · {3:0} ms", "Last optimization\n{0:HH:mm} · Freed {1} · Failed {2} · {3:0} ms");
            Add("上次优化\n{0:MM-dd HH:mm} · 释放 {1}\n处理 {2} 个进程 · 系统清理", "Last optimization\n{0:MM-dd HH:mm} · Freed {1}\nProcessed {2} · System cleanup");

            // 设置
            Add("个性化界面与优化策略 · 配置读取同目录 MemOptSetting.ini", "Personalize the interface and optimization strategy · Reads MemOptSetting.ini beside the exe");
            Add("界面主题", "Interface theme");
            Add("语言", "Language");
            Add("深浅色与磨砂可自由组合", "Combine light / dark with frosted glass");
            Add("浅色", "Light");
            Add("深色", "Dark");
            Add("磨砂玻璃材质", "Frosted glass");
            Add("背景模糊 + 鼠标跟随高光", "Background blur + pointer-follow glow");
            Add("磨砂玻璃调校", "Frosted glass tuning");
            Add("拖动仅预览 · 点击“应用”后生效", "Drag to preview · Click Apply to commit");
            Add("透明度", "Transparency");
            Add("磨砂程度", "Frost level");
            Add("光晕大小", "Glow size");
            Add("光晕强度", "Glow strength");
            Add("内存进度条", "Memory bar");
            Add("柔和四段或经典单色", "Four soft zones or classic single color");
            Add("柔和四段渐变", "Soft 4-zone gradient");
            Add("四段纯色", "4-zone solid");
            Add("经典单色", "Classic single color");
            Add("平滑过渡动画", "Smooth bar animation");
            Add("数值变化时进度条平滑滑过", "Bar glides smoothly when the value changes");
            Add("自动优化", "Auto-optimize");
            Add("后台按阈值自动整理内存", "Optimize memory automatically above threshold");
            Add("内存占用高于阈值时自动优化", "Auto-optimize when memory usage exceeds threshold");
            Add("阈值", "Threshold");
            Add("% 时触发", "% trigger");
            Add("最短间隔", "Min interval");
            Add("分钟", "min");
            Add("仅处理工作集 ≥", "Only processes with working set ≥");
            Add("MB 的进程", "MB");
            Add("同时清理系统缓存与待机内存列表（需要管理员权限）", "Also clear system cache and standby list (requires admin)");
            Add("系统", "System");
            Add("开机自动启动（管理员权限，后台静默运行）", "Start at sign-in (as administrator, silently in background)");
            Add("登录系统后自动运行", "Run automatically after sign-in");
            Add("应用", "Apply");
            Add("完成", "Done");
            Add("关闭", "Close");
            Add("恢复默认", "Reset Defaults");
            Add("仅预览，点击应用后生效", "Preview only · Click Apply to commit");
            Add("● 已应用并保存", "● Applied and saved");
            Add("● 有待应用的修改", "● Pending changes");
            Add("● 已应用，语言将在重新打开设置后完全刷新", "● Applied · Reopen Settings to refresh all text");
            Add("磨砂已关闭", "Frosted glass is off");
            Add("磨砂效果预览", "Frosted glass preview");
            Add("清透", "Clear");
            Add("轻柔", "Soft");
            Add("柔雾", "Hazy");
            Add("浓雾", "Dense fog");
            Add("设置开机自启失败：", "Failed to enable startup: ");
            Add("外观辅助、更新与系统", "Appearance helpers, updates & system");
            Add("跟随 Windows 高对比度主题（开启系统高对比度时自动切换为高对比配色）", "Follow Windows high-contrast theme (switch colors automatically when enabled)");
            Add("开启", "On");
            Add("结果通知", "Result notifications");
            Add("全部结果", "All results");
            Add("重要结果（推荐）", "Important only (recommended)");
            Add("仅错误", "Errors only");
            Add("关闭通知", "Off");
            Add("关闭窗口将最小化到托盘", "Close window minimizes to tray");

            // 托盘
            Add("打开主界面", "Open main window");
            Add("自动内存优化", "Automatic memory optimization");
            Add("自动开启", "Auto ON");
            Add("自动关闭", "Auto OFF");
            Add("自动已暂停", "Paused");
            Add("暂停后台自动优化", "Pause background auto-optimize");
            Add("恢复后台自动优化", "Resume background auto-optimize");
            Add("退出", "Exit");
            Add("退出 MemOpt", "Exit MemOpt");
            Add("内存优化完成", "Memory optimization complete");
            Add("内存优化失败", "Memory optimization failed");
            Add("优化完成", "Optimization complete");
            Add("优化失败", "Optimization failed");
            Add("释放 {0} 内存，处理 {1} 个进程，失败 {2} 个，耗时 {3:0} ms。", "Freed {0}, processed {1} processes, {2} failed, took {3:0} ms.");
            Add("{0}：释放 {1}，处理 {2} 个进程。", "{0}: Freed {1}, processed {2} processes.");
            Add("MemOpt · 内存 {0:0}% · {1}", "MemOpt · Memory {0:0}% · {1}");
            Add("全局快捷键", "Global hotkeys");
            Add("已暂停后台自动优化。", "Background auto-optimize paused.");
            Add("已恢复后台自动优化。", "Background auto-optimize resumed.");
            Add("程序已隐藏到系统托盘，双击或右键托盘图标可打开菜单。", "MemOpt is hidden to the system tray. Double-click or right-click the tray icon to open the menu.");
            Add("发现新版本 ", "New version available: ");
            Add("正在检查更新…", "Checking for updates…");
            Add("当前已是最新版本（最新 ", "You are up to date (latest ");
            Add("快捷键设置失败：", "Hotkey setup failed: ");

            // 高级与维护
            Add("预设、排除规则、保护策略与诊断工具。修改后点击左下角“应用”保存。", "Presets, exclusion rules, protection policies and diagnostic tools. Click Apply (bottom left) to save.");
            Add("优化预设", "Optimization presets");
            Add("当前预设：", "Current preset: ");
            Add("一键切换策略；只修改阈值/间隔/最小工作集，不覆盖排除列表和外观。", "Quickly switch strategies; only threshold / interval / working set are changed, not exclusions or appearance.");
            Add("均衡", "Balanced");
            Add("游戏", "Gaming");
            Add("办公", "Office");
            Add("低内存", "Low Memory");
            Add("进程排除列表", "Process exclusion list");
            Add("进程名用分号或换行分隔，例如 chrome;game.exe；无需写 .exe，重复项会自动清理。", "Separate process names with semicolons or newlines, e.g. chrome;game.exe. The .exe suffix is optional; duplicates are cleaned.");
            Add("活动保护与低内存保护", "Activity protection & low-memory guard");
            Add("避免在游戏、全屏演示或用户正在操作时自动优化；手动优化不受影响。", "Skip automatic optimization during games, fullscreen presentations or while the user is active; manual optimization is unaffected.");
            Add("用户正在操作时延迟自动优化，空闲达到", "Delay auto-optimize while the user is active until idle for");
            Add("秒（0 关闭）", "s (0 = off)");
            Add("检测到全屏游戏、视频全屏或演示模式时暂停自动优化", "Pause auto-optimize during fullscreen games, videos or presentations");
            Add("暂停所有后台自动优化（手动优化、锁屏/唤醒与每日计划仍可用）", "Pause all background auto-optimize (manual, lock/wake and daily schedule still work)");
            Add("持续低内存保护", "Sustained low-memory guard");
            Add("内存占用持续超过", "When memory usage stays above");
            Add("秒后优化，冷却", "s then optimize, cooldown");
            Add("定时计划与场景触发", "Scheduled plan & event triggers");
            Add("每日定时优化，时间 (24 小时制 HH:mm)", "Daily scheduled optimization, time (24h HH:mm)");
            Add("锁屏时触发一次优化", "Optimize once when the screen locks");
            Add("解锁或从睡眠唤醒后触发一次优化", "Optimize once after unlock or waking from sleep");
            Add("计划任务和场景触发属于自动优化；暂停后仍会按这些规则执行。", "Scheduled and event triggers count as auto-optimize; they still run while paused.");
            Add("通知策略: ", "Notification policy: ");
            Add("释放达到", "Notify when freed memory reaches");
            Add("MB 时通知", "MB");
            Add("控制托盘气泡提示；任何策略下都不会弹出全屏窗口。", "Controls tray balloons only; never shows fullscreen windows under any policy.");
            Add("启动后静默检查更新（仅在有新版本时气泡提示）", "Silently check for updates at startup (balloon only when newer version exists)");
            Add("GitHub 仓库（owner/repo 或 Releases 链接）", "GitHub repository (owner/repo or Releases URL)");
            Add("填写仓库后可检查更新", "Fill in a repository to check for updates");
            Add("检查更新只读取 GitHub Releases 最新 tag 并提示，不会自动下载或执行任何文件。", "Update check only reads the latest GitHub Releases tag and notifies; it never downloads or runs files.");
            Add("检查更新", "Check");
            Add("正在检查…", "Checking…");
            Add("配置位置：", "Config location: ");
            Add("配置文件", "Settings file");
            Add("数据目录可写", "Data directory is writable");
            Add("系统维护与故障诊断", "System maintenance & diagnostics");
            Add("一键自检", "Self-test");
            Add("导出诊断报告", "Export report");
            Add("备份配置", "Backup settings");
            Add("恢复配置", "Restore settings");
            Add("打开数据目录", "Open data folder");
            Add("智能推荐", "Smart recommendation");
            Add("采用推荐策略", "Apply recommendation");
            Add("修复配置", "Repair config");
            Add("配置备份/恢复只作用于 MemOptSetting.ini；诊断报告不包含进程命令行、用户名或排除列表之外的路径。", "Backup/restore only affects MemOptSetting.ini; the diagnostics report excludes command lines, usernames and paths outside the exclusion list.");
            Add("说明: 报告不包含进程命令行、用户名、排除列表以外的路径；提交 Issue 前请自行检查是否包含敏感信息。", "Note: the report excludes command lines, usernames and paths outside the exclusion list. Review it for sensitive information before posting an issue.");
            Add("所有修改需点击“应用”后生效", "All changes take effect after clicking Apply");
            Add("已保存并应用（", "Saved and applied (");
            Add("已应用“", "Applied \"");
            Add("”预设：阈值 ", "\" preset: threshold ");
            Add("，间隔 ", ", interval ");
            Add(" 分钟、最小工作集 ", " min, min working set ");
            Add(" MB。", " MB.");
            Add("已恢复后台自动优化", "Background auto-optimize resumed");
            Add("已暂停后台自动优化", "Background auto-optimize paused");
            Add("采用推荐策略", "Apply recommended strategy");
            Add("智能推荐", "Smart recommendation");
            Add("配置已修复并重新加载", "Settings repaired and reloaded");
            Add("配置已重新写入、校正参数范围、清理非法的历史记录行。", "Settings rewritten, parameter ranges corrected and invalid history lines cleaned.");
            Add("配置已备份", "Settings backed up");
            Add("配置已备份到：", "Settings backed up to: ");
            Add("配置已恢复", "Settings restored");
            Add("已从备份恢复配置：", "Settings restored from backup: ");
            Add("已导出 ", "Exported ");
            Add(" 条记录到：\n", " records to:\n");
            Add("已导出 ", "Exported ");
            Add("导出成功", "Export complete");
            Add("导出失败", "Export failed");
            Add("导出失败：", "Export failed: ");
            Add("备份失败", "Backup failed");
            Add("备份失败：", "Backup failed: ");
            Add("恢复失败", "Restore failed");
            Add("恢复失败：", "Restore failed: ");
            Add("诊断报告已导出", "Diagnostics report exported");
            Add("诊断报告已导出：", "Diagnostics report exported: ");
            Add("自检完成：全部通过", "Self-test complete: all passed");
            Add("自检完成：有 ", "Self-test complete: ");
            Add(" 项警告", " warnings");
            Add("更新检查完成", "Update check complete");
            Add("检查更新失败：", "Update check failed: ");
            Add("该时间范围内暂无优化记录", "No optimization records in this period");
            Add("确定清空全部优化历史记录吗？此操作不可撤销。", "Clear all optimization history? This cannot be undone.");
            Add("清空历史", "Clear History");
            Add("清空记录", "Clear");
            Add("刷新", "Refresh");
            Add("导出 CSV", "Export CSV");
            Add("导出优化历史", "Export optimization history");
            Add("选择要恢复的 MemOpt 配置", "Choose a MemOpt settings file to restore");
            Add("时间格式错误", "Invalid time format");
            Add("每日定时时间格式应为 HH:mm，例如 03:00。", "Daily time must be HH:mm, for example 03:00.");
            Add("所选文件不是有效的配置文件（未找到 key=value 行）。", "The selected file is not a valid settings file (no key=value lines found).");
            Add("打开数据目录", "Open data folder");
            Add("无法打开数据目录：", "Cannot open data folder: ");
            Add("未填写仓库，例如 owner/repo。", "Repository not set, e.g. owner/repo.");
            Add("未在响应中找到 release tag。", "No release tag found in the response.");
            Add("部分外观更改将在下次打开窗口时完全生效。", "Some appearance changes fully apply next time the window opens.");
            Add("高级与维护", "Advanced & Maintenance");
            Add("预设备份", "Preset backup");
            Add("已应用并保存", "Applied and saved");

            // 历史表头
            Add("时间", "Time");
            Add("触发", "Trigger");
            Add("处理", "Processed");
            Add("失败", "Failed");
            Add("耗时", "Duration");
            Add("占用前", "Usage before");
            Add("备注", "Note");
            Add("释放", "Freed");
            Add("24 小时", "24 h");
            Add("7 天", "7 days");
            Add("30 天", "30 days");
            Add("最近 24 小时", "Last 24 hours");
            Add("最近 7 天", "Last 7 days");
            Add("最近 30 天", "Last 30 days");
            Add("手动", "Manual");
            Add("阈值自动", "Auto threshold");
            Add("每日计划", "Daily schedule");
            Add("锁屏触发", "Lock trigger");
            Add("唤醒触发", "Wake trigger");
            Add("持续低内存", "Sustained low memory");
            Add("内存使用率趋势（优化前 %）", "Memory usage trend (before optimization %)");
            Add("{0} · 共 {1} 次 · 成功 {2} 次 · 累计释放 {3} · 平均耗时 {4:0} ms", "{0} · {1} runs · {2} succeeded · {3} freed · avg {4:0} ms");

            // 新增功能
            Add("全局快捷键", "Global hotkeys");
            Add("启用全局快捷键", "Enable global hotkeys");
            Add("立即优化快捷键", "Optimize now hotkey");
            Add("暂停 / 恢复快捷键", "Pause / resume hotkey");
            Add("示例：Ctrl+Alt+O；至少包含 Ctrl / Alt / Shift / Win 中的一个", "Example: Ctrl+Alt+O; must include Ctrl / Alt / Shift / Win");
            Add("全局快捷键在所有窗口中都有效，无需打开主界面。", "Global hotkeys work in any window without opening the main window.");
            Add("夜间免打扰", "Night do-not-disturb");
            Add("启用夜间免打扰（自动优化和气泡通知暂停，手动优化不受影响）", "Enable quiet hours (auto-optimize and balloons pause; manual optimize unaffected)");
            Add("开始时间", "Start time");
            Add("结束时间", "End time");
            Add("时间格式 HH:mm，例如 23:00 到 07:00，可以跨午夜。", "24h HH:mm, e.g. 23:00 to 07:00; crossing midnight is supported.");
            Add("精细流程规则", "Per-process rules");
            Add("更细粒度进程策略（每行：进程名|模式|阈值MB）", "Fine-grained process rules (one per line: process|mode|threshold MB)");
            Add("模式：exclude = 始终跳过；threshold = 单独阈值；always = 始终按阈值处理。阈值 MB 仅对非 exclude 模式生效。", "Modes: exclude = always skip; threshold = per-process threshold; always = process whenever threshold is met. Threshold MB applies to non-exclude modes.");
            Add("自动优化时跳过当前前台进程（手动优化不受影响）", "Skip the foreground process during automatic optimization (manual optimize unaffected)");
            Add("自定义预设", "Custom presets");
            Add("预设名称", "Preset name");
            Add("保存预设", "Save Preset");
            Add("删除预设", "Delete Preset");
            Add("应用预设", "Apply Preset");
            Add("从当前设置读取，或直接在下方选择已保存预设。", "Created from current settings, or select a saved preset.");
            Add("选择要应用的预设", "Select a preset to apply");
            Add("预设名称不能为空，也不能包含 | ; = 字符。", "Preset name cannot be empty or contain | ; = characters.");
            Add("预设已保存", "Preset saved");
            Add("预设已删除", "Preset deleted");
            Add("预设已应用", "Preset applied");
            Add("未找到该自定义预设。", "Custom preset not found.");
            Add("排除", "Exclude");
            Add("单独阈值", "Per-process threshold");
            Add("始终按阈值", "Always above threshold");
            Add("夜间免打扰时段：", "Quiet hours: ");
            Add("前台进程保护已开启", "Foreground protection on");
            Add("前台进程保护已关闭", "Foreground protection off");
            Add("已暂停后台自动优化（手动优化仍可用）。", "Background auto-optimize paused (manual still works).");
            Add("已恢复后台自动优化。", "Background auto-optimize resumed.");
            Add("自动优化已重新启用。", "Auto-optimize re-enabled.");
            Add("快捷键注册失败：", "Hotkey registration failed: ");
            Add("快捷键已更新。", "Hotkeys updated.");
            Add("快捷键已停用。", "Hotkeys disabled.");
            Add("当前处于夜间免打扰时段", "Quiet hours are active");
            Add("全屏应用/游戏/演示进行中", "A fullscreen app / game / presentation is active");
            Add("设置未保存：", "Settings not saved: ");
            Add("界面语言", "Interface language");
            Add("界面语言已切换。", "Interface language switched.");
            Add("请检查时间格式：开始与结束时间均应为 HH:mm。", "Check the time format: both start and end must be HH:mm.");
            Add("进程规则中有 ", "Process rules: ");
            Add(" 行无法解析：", " line(s) could not be parsed: ");
            Add("全局快捷键", "Global hotkeys");
            Add("通知策略", "Notification policy");

            // 系统工具中常见的固定文案（用于托盘/高级反馈）
            Add("自动优化已暂停", "Auto-optimize is paused");
            Add("全屏应用/游戏/演示进行中", "A fullscreen app / game / presentation is active");
            Add("用户正在操作，请等待空闲", "User is active; please wait until idle");
            Add("数据目录可写", "Data directory is writable");
            Add("配置文件", "Settings file");
            Add("计划任务 MemOpt 已注册", "Task MemOpt is registered");
            Add("计划任务 MemOpt 未注册", "Task MemOpt is not registered");
            Add("管理员权限", "Administrator");
            Add("标准权限，仅优化进程工作集", "Standard user; only process working sets are optimized");
            Add("内嵌图标资源", "Embedded icon resource");
            Add("内存查询 API", "Memory query API");
            Add("用户活动/全屏检测", "User activity / fullscreen detection");
            Add("开机自启", "Startup");
            Add("Windows 版本", "Windows version");
            Add("程序版本: ", "Program version: ");
            Add("阈值: ", "Threshold: ");
            Add("通知阈值: ", "Notify threshold: ");
            Add("管理员: ", "Administrator: ");
            Add("空闲 ", "Idle ");
            Add(" 秒；全屏=", "s; fullscreen=");
            Add("自动优化: ", "Auto-optimize: ");
            Add("历史记录", "History");
            Add("参数范围", "Parameter ranges");
            Add("）", ")");
            Add("快捷键无效", "Invalid hotkey");
            Add("两个全局快捷键不能相同。", "The two global hotkeys must be different.");
            Add("快捷键不能为空。", "Hotkey cannot be empty.");
            Add("快捷键至少需要 Ctrl、Alt、Shift 或 Win 中的一个修饰键。", "A hotkey needs at least one of Ctrl, Alt, Shift or Win.");
            Add("快捷键格式不正确。", "Invalid hotkey format.");
            Add("不支持的按键名称。", "Unsupported key name.");
            Add("进程规则格式错误", "Invalid process rule");
            Add("已应用“{0}”预设：阈值 {1}%、间隔 {2} 分钟、最小工作集 {3} MB。", "Applied preset \"{0}\": threshold {1}%, interval {2} min, min working set {3} MB.");
            Add("确定删除预设“{0}”吗？", "Delete custom preset \"{0}\"?");
            Add("CSV 文件 (*.csv)|*.csv", "CSV files (*.csv)|*.csv");
            Add("文本文件 (*.txt)|*.txt", "Text files (*.txt)|*.txt");
            Add("MemOpt 配置 (*.ini)|*.ini", "MemOpt settings (*.ini)|*.ini");
            Add("所有文件 (*.*)|*.*", "All files (*.*)|*.*");
            Add("失败：", "Failed: ");
            Add("默认快捷键被其他程序占用，已自动改用 ", "The default hotkeys were occupied; switched automatically to ");
            Add("快捷键已自动调整：", "Hotkeys adjusted automatically: ");
            Add("。", ".");

            // 鸣谢榜单与赞助
            Add("MemOpt · 鸣谢榜单", "MemOpt · Thanks");
            Add("鸣谢榜单", "Thanks");
            Add("感谢每一位支持 MemOpt 的朋友", "Thank you to everyone supporting MemOpt");
            Add("爱发电公开名单", "Public sponsor list");
            Add("共 {0} 位", "{0} sponsors");
            Add("正在读取爱发电公开名单…", "Loading the public sponsor list…");
            Add("暂时无法连接爱发电", "Unable to reach Afdian right now");
            Add("请检查网络后点击“刷新”重试。", "Check your network and click Refresh to try again.");
            Add("还没有赞助者，期待你的支持", "No sponsors yet — your support is welcome!");
            Add("打开爱发电主页", "Open Afdian page");
            Add("刷新", "Refresh");
            Add("关闭", "Close");
            Add("昵称来自爱发电公开名单，并合并同目录 鸣谢名单.txt", "Names come from the public Afdian list and 鸣谢名单.txt in the app folder");
            Add("未能连接爱发电，当前仅显示本地 鸣谢名单.txt", "Afdian is unreachable; showing local 鸣谢名单.txt only");

            // 英文界面补充：托盘、高级与维护、系统工具动态文案
            Add("设置…", "Settings…");
            Add("节日彩蛋…", "Festival Extras…");
            Add("节日彩蛋", "Festival Extras");
            Add("节日", "Festivals");
            Add("% 达", "% for");
            Add("自动优化释放达到", "Notify when auto-optimize frees at least");
            Add("手动优化、锁屏/唤醒和每日计划仍会按需执行。", "Manual optimize, lock/unlock and the daily schedule still run when needed.");
            Add("开机自启设置失败：", "Failed to set up startup: ");
            Add("注册开机自启任务失败（需要管理员权限）：", "Failed to register the startup task (administrator rights required): ");
            Add("移除开机自启任务失败：", "Failed to remove the startup task: ");
            Add("未知错误", "Unknown error");
            Add("立即优化快捷键 {0} 注册失败：可能已被其他程序占用（错误 {1}）。", "Optimize hotkey {0} could not be registered: it may be in use by another app (error {1}).");
            Add("暂停/恢复快捷键 {0} 注册失败：可能已被其他程序占用（错误 {1}）。", "Pause/resume hotkey {0} could not be registered: it may be in use by another app (error {1}).");
            Add("立即优化快捷键无效：{0}", "Invalid optimize hotkey: {0}");
            Add("暂停/恢复快捷键无效：{0}", "Invalid pause/resume hotkey: {0}");
            Add("备份 MemOpt 配置", "Back up MemOpt settings");
            Add("选择要恢复的 MemOpt 配置", "Choose a MemOpt settings backup");
            Add("是否采用该推荐策略？仅修改阈值、间隔与最小工作集。", "Apply the recommended strategy? Only threshold, interval and minimum working set will change.");
            Add("智能推荐", "Smart recommendation");
            Add("已采用推荐策略", "Recommended strategy applied");
            Add("已采用推荐策略：", "Recommended strategy applied: ");
            Add("备份配置", "Back up settings");
            Add("恢复配置", "Restore settings");
            Add("打开数据目录", "Open data folder");
            Add("采用推荐策略", "Use recommended");
            Add("导出诊断报告", "Export diagnostics report");
            Add("[通过] ", "[PASS] ");
            Add("[警告] ", "[WARN] ");
            Add("自检完成：全部通过", "Self-test complete: all passed");
            Add("自检完成：有 ", "Self-test complete: ");
            Add(" 项警告", " warning(s)");
            Add("配置位置：", "Settings location: ");
            Add("配置已修复并重新加载", "Settings repaired and reloaded");
            Add("诊断报告已导出：", "Diagnostics report exported: ");
            Add("诊断报告已导出", "Diagnostics report exported");
            Add("导出失败：", "Export failed: ");
            Add("导出失败", "Export failed");
            Add("配置已备份到：", "Settings backed up to: ");
            Add("备份失败：", "Backup failed: ");
            Add("备份失败", "Backup failed");
            Add("所选文件不是有效的配置文件（未找到 key=value 行）。", "The selected file is not a valid settings file (no key=value lines found).");
            Add("恢复失败", "Restore failed");
            Add("恢复失败：", "Restore failed: ");
            Add("已从备份恢复配置：", "Settings restored from: ");
            Add("\n部分外观更改将在下次打开窗口时完全生效。", "\nSome appearance changes will fully apply the next time a window opens.");
            Add("无法打开数据目录：", "Unable to open the data folder: ");
            Add("当前预设：", "Current preset: ");
            Add("正在检查…", "Checking…");
            Add("更新检查完成", "Update check complete");
            Add("未填写仓库，例如 owner/repo。", "No repository set (e.g. owner/repo).");
            Add("未在响应中找到 release tag。", "No release tag found in the response.");
            Add("发现新版本 {0}（当前 {1}）。", "New version available: {0} (current {1}).");
            Add(" 下载地址：", " Download: ");
            Add("当前已是最新版本（最新 {0}，当前 {1}）。", "You are up to date (latest {0}, current {1}).");
            Add("检查更新失败：", "Update check failed: ");
            Add("检测到物理内存约 {0} GB，建议阈值 {1}%、间隔 {2} 分钟、最小工作集 {3} MB。", "Detected about {0} GB of physical memory. Suggested threshold {1}%, interval {2} min, minimum working set {3} MB.");
            Add("已提升，可清理系统缓存/待机列表", "Elevated; system caches and standby lists can be cleaned");
            Add("总内存 {0}，当前占用 {1}%", "Total {0}, current usage {1}%");
            Add("GlobalMemoryStatusEx 返回无效数据", "GlobalMemoryStatusEx returned invalid data");
            Add("（尚未写入，点击修复可创建）", " (not written yet; click Repair to create)");
            Add("已读取 {0} 个有效配置项", "Read {0} valid setting entries");
            Add("无配置时使用默认值", "Using defaults (no settings file yet)");
            Add("阈值/间隔/排除等参数在安全范围内", "Threshold, interval and exclusion settings are within safe ranges");
            Add("存在越界参数，点击修复可自动校正", "Some values are out of range; click Repair to fix them automatically");
            Add("{0} 条记录，文件：{1}", "{0} entries, file: {1}");
            Add("空闲 {0} 秒；全屏={1}", "Idle {0}s; fullscreen={1}");
            Add("是", "Yes");
            Add("否", "No");
            Add("MemOpt.memopt.ico 已嵌入", "MemOpt.memopt.ico is embedded");
            Add("未找到内嵌资源，将使用 exe 关联图标兜底", "Embedded icon not found; falling back to the executable icon");
            Add("配置对象为空", "Settings object is empty");
            Add("已重新写入配置、校正参数范围、清理非法的历史记录行。", "Settings rewritten, parameter ranges corrected, and invalid history rows removed.");
            Add("生成时间(本地): ", "Generated (local time): ");
            Add("配置文件: MemOptSetting.ini（程序目录）", "Settings file: MemOptSetting.ini (app folder)");
            Add("阈值: {0}%  间隔: {1} 分钟  最小工作集: {2} MB", "Threshold: {0}%  Interval: {1} min  Min working set: {2} MB");
            Add("排除列表: ", "Exclusions: ");
            Add("(空)", "(empty)");
            Add("说明: 报告不包含进程命令行、用户名、排除列表以外的路径；提交 Issue 前请自行检查是否包含敏感信息。", "Note: This report excludes command lines, usernames, and paths outside the exclusion list. Review it for sensitive details before posting an issue.");
            Add("已暂停", "Paused");
            Add("开启", "On");
        }

        public static void SetLanguage(string code)
        {
            string c = (code ?? "zh-CN").Trim();
            if (c.StartsWith("en", StringComparison.OrdinalIgnoreCase)) c = "en-US";
            else if (c.StartsWith("zh", StringComparison.OrdinalIgnoreCase)) c = "zh-CN";
            else c = "zh-CN";
            Language = c;
            English = c == "en-US";
        }

        public static string T(string zh)
        {
            if (zh == null) return "";
            if (English)
            {
                string en;
                if (En.TryGetValue(zh, out en)) return en;
                string zh2;
                if (Zh.TryGetValue(zh, out zh2)) return zh; // already English
                return zh;
            }
            else
            {
                string zh2;
                if (Zh.TryGetValue(zh, out zh2)) return zh2;
                return zh;
            }
        }

        public static string Fmt(string zhFormat, params object[] args)
        {
            string f = T(zhFormat);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, f, args);
            }
            catch
            {
                return f;
            }
        }

        public static string Reason(string zh)
        {
            if (string.IsNullOrEmpty(zh)) return "";
            if (!English) return zh;
            string prefix = "用户正在操作，空闲 ";
            if (zh.StartsWith(prefix, StringComparison.Ordinal))
            {
                int idx = zh.IndexOf(" 秒后再试", StringComparison.Ordinal);
                if (idx > prefix.Length)
                {
                    string n = zh.Substring(prefix.Length, idx - prefix.Length);
                    return "User is active; retry after " + n + "s idle";
                }
            }
            return T(zh);
        }

        public static string KeyText(string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string k = key.Trim().ToLowerInvariant();
            if (k == "zh-cn" || k == "zh") return "简体中文";
            if (k == "en-us" || k == "en") return "English";
            return key;
        }

        public static void Apply(Control root)
        {
            if (root == null) return;
            ApplyOne(root);
        }

        private static void ApplyOne(Control c)
        {
            if (c == null) return;
            bool skipText = c is TextBoxBase || c is NumericUpDown || c is SoftNumeric || c is SoftSlider || c is PillSwitch;
            if (!skipText && !string.IsNullOrEmpty(c.Text))
            {
                c.Text = T(c.Text);
            }
            ComboBox cb = c as ComboBox;
            if (cb != null && cb.Name != "cmbLanguage")
            {
                for (int i = 0; i < cb.Items.Count; i++)
                {
                    string t = cb.Items[i] as string;
                    if (t != null) cb.Items[i] = T(t);
                }
            }
            foreach (Control child in c.Controls)
            {
                ApplyOne(child);
            }
        }
    }
}
