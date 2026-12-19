using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace MemOptLite
{
    // Lite 版只保留三件事：立即优化、按阈值/间隔自动优化、登录后以管理员权限自启。
    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly Settings settings;
        private readonly NotifyIcon tray;
        private readonly System.Windows.Forms.Timer ticker;
        private readonly MainForm form;
        private readonly ToolStripMenuItem autoItem;
        private bool busy;
        private bool exiting;
        private bool trayHideNoticeShown;
        private OptimizationResult lastResult;
        private DateTime lastOptimizeLocal = DateTime.MinValue;

        public bool Exiting { get { return exiting; } }
        public Settings Settings { get { return settings; } }
        public OptimizationResult LastResult { get { return lastResult; } }

        public TrayAppContext(bool startMinimized)
        {
            settings = Settings.Load();

            // 首次运行（已是管理员）时自动注册登录自启任务，之后可在主界面取消。
            if (!settings.StartupInitialized)
            {
                try
                {
                    if (MemoryOptimizer.IsAdministrator()) StartupManager.SetEnabled(true);
                }
                catch { }
                settings.StartupInitialized = true;
                settings.Save();
            }
            if (settings.LastOptimizeUtcTicks > 0)
            {
                try { lastOptimizeLocal = new DateTime(settings.LastOptimizeUtcTicks, DateTimeKind.Utc).ToLocalTime(); }
                catch { lastOptimizeLocal = DateTime.MinValue; }
            }

            tray = new NotifyIcon();
            tray.Icon = AppIcon.Get();
            tray.Text = "MemOpt Lite · 内存优化";
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem openItem = new ToolStripMenuItem("打开主界面");
            openItem.Click += delegate { ShowMain(); };
            ToolStripMenuItem optItem = new ToolStripMenuItem("立即优化");
            optItem.Click += delegate { OptimizeNow(true); };
            autoItem = new ToolStripMenuItem("自动优化");
            autoItem.CheckOnClick = true;
            autoItem.Checked = settings.AutoOptimize;
            autoItem.CheckedChanged += delegate { SetAutoOptimize(autoItem.Checked); };
            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出程序");
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.Add(openItem);
            menu.Items.Add(optItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(autoItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowMain(); };
            tray.Visible = true;

            form = new MainForm(this);
            IntPtr unused = form.Handle; // 提前创建窗口句柄，便于后台优化完成后安全回到界面线程。
            if (lastResult != null) form.UpdateResult(lastResult);

            ticker = new System.Windows.Forms.Timer();
            ticker.Interval = 1000;
            ticker.Tick += delegate { OnTick(); };
            ticker.Start();

            if (!startMinimized) ShowMain();
        }

        public void ShowMain()
        {
            if (form.Visible && form.WindowState != FormWindowState.Minimized) { form.Activate(); return; }
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            form.Show();
            form.Activate();
            form.RefreshFromSettings();
            form.UpdateStats(MemoryOptimizer.GetStatus());
        }

        public void NotifyHiddenToTray()
        {
            if (trayHideNoticeShown) return;
            trayHideNoticeShown = true;
            try { tray.ShowBalloonTip(2000, "MemOpt Lite", "已隐藏到系统托盘，仍在后台运行。", ToolTipIcon.Info); } catch { }
        }

        public void SetAutoOptimize(bool enabled)
        {
            settings.AutoOptimize = enabled;
            settings.Save();
            SyncTrayAuto();
            form.RefreshFromSettings();
        }

        public void SetThreshold(int value)
        {
            settings.ThresholdPercent = Math.Max(50, Math.Min(99, value));
            settings.Save();
        }

        public void SetInterval(int value)
        {
            settings.IntervalMinutes = Math.Max(1, Math.Min(240, value));
            settings.Save();
        }

        public void SetStartup(bool enabled)
        {
            try
            {
                StartupManager.SetEnabled(enabled);
                settings.StartupInitialized = true;
                settings.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(form, "设置开机自动启动失败：\n" + ex.Message, "MemOpt Lite",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            form.RefreshFromSettings();
        }

        public void OptimizeNow(bool manual)
        {
            if (busy) return;
            busy = true;
            form.SetBusy(true);
            ThreadPool.QueueUserWorkItem(delegate
            {
                OptimizationResult r;
                try { r = MemoryOptimizer.Optimize(20, false); }
                catch (Exception ex)
                {
                    r = new OptimizationResult();
                    r.Error = ex.Message;
                    r.Time = DateTime.Now;
                }
                Ui(delegate
                {
                    busy = false;
                    lastResult = r;
                    lastOptimizeLocal = r.Time;
                    settings.LastOptimizeUtcTicks = DateTime.UtcNow.Ticks;
                    settings.Save();
                    form.SetBusy(false);
                    form.UpdateResult(r);
                    if (manual)
                    {
                        try
                        {
                            string msg = string.IsNullOrEmpty(r.Error)
                                ? ("优化完成，释放 " + MemoryOptimizer.FormatSize(r.FreedBytes) + "，处理 " + r.ProcessCount + " 个进程。")
                                : ("优化完成，但出现错误：" + r.Error);
                            tray.ShowBalloonTip(2500, "MemOpt Lite", msg, ToolTipIcon.Info);
                        }
                        catch { }
                    }
                });
            });
        }

        private void OnTick()
        {
            if (form.Visible && form.WindowState != FormWindowState.Minimized)
            {
                try { form.UpdateStats(MemoryOptimizer.GetStatus()); } catch { }
            }
            if (!settings.AutoOptimize || busy) return;
            long intervalTicks = TimeSpan.FromMinutes(settings.IntervalMinutes).Ticks;
            if (settings.LastOptimizeUtcTicks > 0 && DateTime.UtcNow.Ticks - settings.LastOptimizeUtcTicks < intervalTicks) return;
            MemStatus st;
            try { st = MemoryOptimizer.GetStatus(); } catch { return; }
            if (st.UsedPercent >= settings.ThresholdPercent) OptimizeNow(false);
        }

        private void SyncTrayAuto()
        {
            if (autoItem.Checked != settings.AutoOptimize)
            {
                // 设置 Checked 会触发 CheckedChanged，但此时 settings 已经一致，重复保存无副作用。
                autoItem.Checked = settings.AutoOptimize;
            }
        }

        public void ExitApp()
        {
            exiting = true;
            try { ticker.Stop(); } catch { }
            try { tray.Visible = false; tray.Dispose(); } catch { }
            try { form.Close(); } catch { }
            Application.Exit();
        }

        private void Ui(Action action)
        {
            try
            {
                if (form.IsHandleCreated) form.BeginInvoke(action);
                else action();
            }
            catch { }
        }
    }
}
