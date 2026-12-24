// Lite 版轻量本地化：两张按键索引的文案表（简体中文 / English）。
// 不依赖资源文件或卫星程序集，csc 单文件即可编译；切换语言时触发 LanguageChanged，
// 主窗口、托盘菜单与已打开的鸣谢窗口订阅后立即刷新文案和布局。
using System;
using System.Collections.Generic;
using System.Globalization;

namespace MemOptLite
{
    internal static class LiteLoc
    {
        public const string Chinese = "zh-CN";
        public const string English = "en-US";

        // 语言下拉框的显示项：始终用各自语言书写，方便在任一种界面语言下找到切换入口。
        public static readonly string[] DisplayNames = new string[] { "简体中文", "English" };
        public static readonly string[] Codes = new string[] { Chinese, English };

        private static string current = Chinese;

        // 当前界面语言变化后触发；订阅者负责刷新自己的文案与布局。
        public static event EventHandler LanguageChanged;

        public static string Current { get { return current; } }
        public static bool IsEnglish { get { return current == English; } }

        // 把 ini 中的任意写法归一化为 zh-CN 或 en-US；缺失/未知值回退到默认的 zh-CN。
        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return Chinese;
            string c = code.Trim().Replace('_', '-').ToLowerInvariant();
            if (c == "en" || c.StartsWith("en-", StringComparison.Ordinal)) return English;
            return Chinese;
        }

        public static int IndexOf(string code)
        {
            return Normalize(code) == English ? 1 : 0;
        }

        public static string CodeAt(int index)
        {
            return index == 1 ? English : Chinese;
        }

        // 设置当前语言；值未变化时不重复触发事件。
        public static void SetLanguage(string code)
        {
            string next = Normalize(code);
            if (next == current) return;
            current = next;
            EventHandler handler = LanguageChanged;
            if (handler != null) handler(null, EventArgs.Empty);
        }

        // 读取当前语言的文案；缺失的键回退到中文表，再回退到键名本身。
        public static string T(string key)
        {
            Dictionary<string, string> table = IsEnglish ? En : Zh;
            string value;
            if (table.TryGetValue(key, out value)) return value;
            if (Zh.TryGetValue(key, out value)) return value;
            return key;
        }

        // 带 {0} {1} 占位符的文案格式化。
        public static string F(string key, params object[] args)
        {
            return string.Format(CultureInfo.CurrentCulture, T(key), args);
        }

        private static readonly Dictionary<string, string> Zh = new Dictionary<string, string>
        {
            // 应用与主窗口
            { "app.title", "MemOpt Lite · 内存优化" },
            { "main.subtitle", "极简内存优化 · 只保留核心功能" },
            { "main.caption", "内存占用" },
            { "main.status.reading", "读取中" },
            { "main.status.optimize", "建议优化" },
            { "main.status.high", "占用偏高" },
            { "main.status.ok", "运行平稳" },
            { "main.memInfo.loading", "正在读取系统内存…" },
            { "main.memInfo", "已用 {0}   ·   可用 {1}   ·   共 {2}" },
            { "main.optimize", "立即优化" },
            { "main.optimizing", "正在优化…" },
            { "main.last.none", "上次优化：暂无记录" },
            { "main.last.head", "上次优化 {0} · " },
            { "main.last.partial", "部分失败：{0}" },
            { "main.last.ok", "释放 {0}\r\n处理 {1} 个进程" },
            { "main.autoTitle", "自动优化" },
            { "main.autoCheck", "内存占用高于阈值时自动优化" },
            { "main.threshold", "阈值" },
            { "main.triggerSuffix", "% 时触发" },
            { "main.intervalLabel", "最短间隔" },
            { "main.unitMinutes", "分钟" },
            { "main.startupCheck", "开机自动启动（管理员权限，后台静默运行）" },
            { "main.hide", "隐藏到托盘" },
            { "main.exit", "退出程序" },
            { "main.sponsor", "赞助me!" },
            { "main.thanks", "鸣谢榜单" },
            { "main.language", "语言" },
            { "main.festival", "节日彩蛋…" },

            // 提示气泡（ToolTip）
            { "tip.language", "切换界面语言" },
            { "tip.threshold", "内存占用达到该百分比时触发自动优化（50–99）" },
            { "tip.interval", "两次自动优化之间的最短间隔（1–240 分钟）" },
            { "tip.sponsor", "打开作者的爱发电主页" },
            { "tip.festival", "打开节日彩蛋设置" },

            // 托盘菜单与气泡
            { "tray.open", "打开主界面" },
            { "tray.optimizeNow", "立即优化" },
            { "tray.auto", "自动优化" },
            { "tray.festival", "节日彩蛋…" },
            { "tray.exit", "退出程序" },
            { "tray.hidden", "已隐藏到系统托盘，仍在后台运行。" },
            { "tray.optimizeDone", "优化完成，释放 {0}，处理 {1} 个进程。" },
            { "tray.optimizeDoneError", "优化完成，但出现错误：{0}" },
            { "tray.startupFailed", "设置开机自动启动失败：\n{0}" },

            // 程序启动
            { "program.alreadyRunning", "MemOpt Lite 已在运行，请在系统托盘查看。" },
            { "program.startupFailed", "MemOpt Lite 启动失败：\n{0}" },

            // 开机自启（计划任务）
            { "startup.enableFailed", "注册开机自启任务失败（需要管理员权限）：" },
            { "startup.removeFailed", "移除开机自启任务失败：" },
            { "startup.unknownError", "未知错误" },
            { "startup.taskDescription", "MemOpt Lite 内存优化：登录时以管理员权限后台启动" },

            // 鸣谢榜单
            { "thanks.title", "MemOpt Lite · 鸣谢榜单" },
            { "thanks.heading", "鸣谢榜单" },
            { "thanks.subtitle", "感谢每一位支持 MemOpt Lite 的朋友" },
            { "thanks.listHeading", "爱发电公开名单" },
            { "thanks.count", "共 {0} 位" },
            { "thanks.countOne", "共 1 位" },
            { "thanks.loading", "正在读取爱发电公开名单…" },
            { "thanks.netError", "暂时无法连接爱发电\r\n请检查网络后点击“刷新”重试。" },
            { "thanks.empty", "还没有赞助者，期待你的支持" },
            { "thanks.open", "打开爱发电主页" },
            { "thanks.refresh", "刷新" },
            { "thanks.close", "关闭" },
            { "thanks.footerOk", "昵称来自爱发电公开名单，并合并同目录 鸣谢名单.txt" },
            { "thanks.footerOffline", "未能连接爱发电，当前仅显示本地 鸣谢名单.txt" }
        };

        private static readonly Dictionary<string, string> En = new Dictionary<string, string>
        {
            // Application & main window
            { "app.title", "MemOpt Lite · Memory Optimizer" },
            { "main.subtitle", "Minimal memory optimizer · only the essentials" },
            { "main.caption", "Memory in use" },
            { "main.status.reading", "Reading…" },
            { "main.status.optimize", "Optimization advised" },
            { "main.status.high", "Usage is high" },
            { "main.status.ok", "Running smoothly" },
            { "main.memInfo.loading", "Reading system memory…" },
            { "main.memInfo", "Used {0}   ·   Available {1}   ·   Total {2}" },
            { "main.optimize", "Optimize now" },
            { "main.optimizing", "Optimizing…" },
            { "main.last.none", "Last optimized: none yet" },
            { "main.last.head", "Last optimized {0} · " },
            { "main.last.partial", "partially failed: {0}" },
            { "main.last.ok", "Freed {0}\r\nProcessed {1} processes" },
            { "main.autoTitle", "Auto optimize" },
            { "main.autoCheck", "Optimize automatically when memory usage exceeds the threshold" },
            { "main.threshold", "Threshold" },
            { "main.triggerSuffix", "% used" },
            { "main.intervalLabel", "Min. interval" },
            { "main.unitMinutes", "min" },
            { "main.startupCheck", "Start automatically at sign-in (administrator, runs silently in background)" },
            { "main.hide", "Hide to tray" },
            { "main.exit", "Exit" },
            { "main.sponsor", "Sponsor me!" },
            { "main.thanks", "Thanks" },
            { "main.language", "Language" },
            { "main.festival", "Festival Extras…" },

            // Tooltips
            { "tip.language", "Switch interface language" },
            { "tip.threshold", "Trigger automatic optimization when memory usage reaches this percentage (50–99)" },
            { "tip.interval", "Minimum time between automatic optimizations (1–240 minutes)" },
            { "tip.sponsor", "Open the author's Afdian page" },
            { "tip.festival", "Open festival extras settings" },

            // Tray menu & balloons
            { "tray.open", "Open main window" },
            { "tray.optimizeNow", "Optimize now" },
            { "tray.auto", "Auto optimize" },
            { "tray.festival", "Festival Extras…" },
            { "tray.exit", "Exit" },
            { "tray.hidden", "Hidden to the system tray; still running in the background." },
            { "tray.optimizeDone", "Optimization complete. Freed {0}; processed {1} processes." },
            { "tray.optimizeDoneError", "Optimization finished with an error: {0}" },
            { "tray.startupFailed", "Failed to change the start-at-sign-in setting:\n{0}" },

            // Program startup
            { "program.alreadyRunning", "MemOpt Lite is already running. Check the system tray." },
            { "program.startupFailed", "MemOpt Lite failed to start:\n{0}" },

            // Start at sign-in (scheduled task)
            { "startup.enableFailed", "Failed to register the start-at-sign-in task (administrator rights required): " },
            { "startup.removeFailed", "Failed to remove the start-at-sign-in task: " },
            { "startup.unknownError", "Unknown error" },
            { "startup.taskDescription", "MemOpt Lite memory optimizer: starts in the background with administrator rights at sign-in" },

            // Thank-you list
            { "thanks.title", "MemOpt Lite · Thank-you List" },
            { "thanks.heading", "Thank-you List" },
            { "thanks.subtitle", "Thank you to everyone who supports MemOpt Lite" },
            { "thanks.listHeading", "Afdian public sponsor list" },
            { "thanks.count", "{0} supporters" },
            { "thanks.countOne", "1 supporter" },
            { "thanks.loading", "Loading the public Afdian list…" },
            { "thanks.netError", "Unable to reach Afdian right now.\r\nCheck your connection and click “Refresh” to try again." },
            { "thanks.empty", "No supporters yet — your support is welcome!" },
            { "thanks.open", "Open Afdian page" },
            { "thanks.refresh", "Refresh" },
            { "thanks.close", "Close" },
            { "thanks.footerOk", "Names come from the public Afdian list, merged with 鸣谢名单.txt in the same folder" },
            { "thanks.footerOffline", "Afdian is unreachable; showing only the local 鸣谢名单.txt" }
        };
    }
}
