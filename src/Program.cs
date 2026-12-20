// 引入 System 基础类型、异常和比较等通用功能。
using System;
// 引入绘图类型，用于创建位图、画笔和图标。
using System.Drawing;
// 引入 Drawing2D，用于启用图标绘制的抗锯齿效果。
using System.Drawing.Drawing2D;
// 引入 IO，用于读取嵌入程序集的 Logo 图标资源。
using System.IO;
// 引入 Reflection，用于定位嵌入的图标资源。
using System.Reflection;
// 引入线程类型，以便创建系统级互斥量并避免重复启动。
using System.Threading;
// 引入 Windows 窗体与托盘消息框等桌面 UI 功能。
using System.Windows.Forms;

namespace MemOpt
{
    // 程序入口类：负责启动参数、单实例限制以及托盘应用的消息循环。
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            // --minimized 由计划任务自启时传入，用于启动后隐藏主窗口。
            bool startMinimized = false;
            if (args != null)
            {
                foreach (string a in args)
                {
                    // 参数比较忽略大小写；大小写不同仍表示同一个启动选项。
                    if (string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase))
                    {
                        startMinimized = true;
                    }
                }
            }
            // 读取界面语言，让单实例提示等启动信息也使用用户选择的语言。
            try
            {
                Settings bootSettings = Settings.Load();
                Loc.SetLanguage(bootSettings.Language);
            }
            catch { }

            // Mutex 名称中的 Local 限定为当前 Windows 会话；createdNew 为 true 时只有当前进程允许启动。
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\MemOpt.SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // 已有实例时提示用户查看托盘，而不是再创建重复窗口或后台定时器。
                    MessageBox.Show(Loc.T("MemOpt 已经在运行，请查看系统托盘图标。"), Loc.T("MemOpt · 内存优化"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // 旧版本使用 HKCU Run 启动项（无管理员权限），升级后统一改为计划任务
                StartupManager.RemoveLegacyRunEntry();

                // 启用 Windows 原生控件视觉样式，并使用兼容的文本渲染方式。
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                // ApplicationContext 保存托盘图标、定时器和主窗口，直到用户退出应用。
                Application.Run(new TrayAppContext(startMinimized));
            }
        }
    }

    // 集中创建应用图标；图标句柄缓存后可由托盘、窗口等控件重复使用。
    internal static class AppIcon
    {
        // 缓存图标，避免每次打开窗口都重新绘制位图和句柄。
        private static Icon icon;

        public static Icon Get()
        {
            if (icon != null) return icon;
            // 优先使用与 Logo 同源的嵌入 ICO（含 16–256 多尺寸），保证托盘、标题栏和 exe 图标一致。
            try
            {
                using (Stream resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("MemOpt.memopt.ico"))
                {
                    if (resource != null)
                    {
                        using (MemoryStream copy = new MemoryStream())
                        {
                            resource.CopyTo(copy);
                            copy.Position = 0;
                            icon = new Icon(copy);
                            return icon;
                        }
                    }
                }
            }
            catch { }

            // 资源不可用时退回 Windows 从 exe 中提取的图标。
            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null)
                {
                    icon = exeIcon;
                    return icon;
                }
            }
            catch { }

            // 最后兜底：绘制旧版蓝底白柱图标，避免任何情况下托盘图标为空。
            // 32 x 32 位图足以作为托盘图标并保留清晰的抗锯齿边缘。
            using (Bitmap bmp = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.Clear(Color.Transparent);
                    // 蓝色圆形作为图标底色。
                    using (SolidBrush bg = new SolidBrush(Color.FromArgb(37, 99, 235)))
                    {
                        g.FillEllipse(bg, 1, 1, 30, 30);
                    }
                    // 白色柱状形状象征占用内存随高度变化，并统一构成 MemOpt 品牌图标。
                    using (SolidBrush fg = new SolidBrush(Color.White))
                    {
                        g.FillRectangle(fg, 9, 19, 4, 6);
                        g.FillRectangle(fg, 14, 15, 4, 10);
                        g.FillRectangle(fg, 19, 10, 4, 15);
                    }
                }
                icon = Icon.FromHandle(bmp.GetHicon());
            }
            return icon;
        }
    }
}
