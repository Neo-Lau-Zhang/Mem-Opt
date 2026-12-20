using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

namespace MemOptLite
{
    internal static class AppIcon
    {
        private static Icon cached;

        public static Icon Get()
        {
            if (cached != null) return cached;
            try
            {
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("MemOptLite.memopt.ico"))
                {
                    if (s != null)
                    {
                        using (MemoryStream copy = new MemoryStream())
                        {
                            s.CopyTo(copy);
                            copy.Position = 0;
                            cached = new Icon(copy);
                            return cached;
                        }
                    }
                }
            }
            catch { }
            try
            {
                cached = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (cached != null) return cached;
            }
            catch { }
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(78, 111, 213)))
                    g.FillEllipse(b, 1, 1, 30, 30);
                using (SolidBrush w = new SolidBrush(Color.White))
                {
                    g.FillRectangle(w, 8, 18, 3, 6);
                    g.FillRectangle(w, 14, 12, 3, 12);
                    g.FillRectangle(w, 20, 8, 3, 16);
                }
            }
            cached = Icon.FromHandle(bmp.GetHicon());
            return cached;
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool startMinimized = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    if (string.Equals(args[i], "--minimized", StringComparison.OrdinalIgnoreCase)) startMinimized = true;
                }
            }

            // 在可能弹出的启动提示之前先按配置初始化界面语言。
            try { LiteLoc.SetLanguage(Settings.Load().Language); } catch { }

            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\MemOptLite.SingleInstance", out created))
            {
                if (!created)
                {
                    MessageBox.Show(LiteLoc.T("program.alreadyRunning"), "MemOpt Lite",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try
                {
                    StartupManager.RemoveLegacyRunEntry();
                    Application.Run(new TrayAppContext(startMinimized));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(LiteLoc.F("program.startupFailed", ex.Message), "MemOpt Lite",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                GC.KeepAlive(mutex);
            }
        }
    }
}
