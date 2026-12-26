using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using MemOpt.Shared;

namespace MemOptLite
{
    // Lite 版只保留三件事：立即优化、按阈值/间隔自动优化、登录后以管理员权限自启。
    internal sealed class TrayAppContext : ApplicationContext
    {
        private readonly Settings settings;
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip menu;
        private readonly ToolStripMenuItem openItem;
        private readonly ToolStripMenuItem optItem;
        private readonly ToolStripMenuItem autoItem;
        private readonly ToolStripMenuItem festivalItem;
        private readonly ToolStripMenuItem exitItem;
        private readonly System.Windows.Forms.Timer ticker;
        private readonly MainForm form;
        private bool busy;
        private bool exiting;
        private bool trayHideNoticeShown;
        private OptimizationResult lastResult;
        private DateTime lastOptimizeLocal = DateTime.MinValue;
        private FestivalDialog festivalDialog;
        private DateTime lastFestivalDay = DateTime.MinValue;
        private bool festivalChecked;

        public bool Exiting { get { return exiting; } }
        public Settings Settings { get { return settings; } }
        public OptimizationResult LastResult { get { return lastResult; } }

        public TrayAppContext(bool startMinimized)
        {
            settings = Settings.Load();
            // 先按配置里的语言初始化本地化，再创建托盘菜单与主窗口。
            LiteLoc.SetLanguage(settings.Language);
            settings.Language = LiteLoc.Current;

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
            tray.Text = LiteLoc.T("app.title");
            menu = new ContextMenuStrip();
            openItem = new ToolStripMenuItem();
            openItem.Click += delegate { ShowMain(); };
            optItem = new ToolStripMenuItem();
            optItem.Click += delegate { OptimizeNow(true); };
            autoItem = new ToolStripMenuItem();
            autoItem.CheckOnClick = true;
            autoItem.Checked = settings.AutoOptimize;
            autoItem.CheckedChanged += delegate { SetAutoOptimize(autoItem.Checked); };
            festivalItem = new ToolStripMenuItem();
            festivalItem.Click += delegate { OpenFestivalSettings(); };
            exitItem = new ToolStripMenuItem();
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.Add(openItem);
            menu.Items.Add(optItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(autoItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(festivalItem);
            festivalItem.Visible = false; // UI 中隐藏节日彩蛋入口
            menu.Items[4].Visible = false; // 隐藏其前面的分组线
            menu.Items.Add(exitItem);
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowMain(); };
            tray.Visible = true;

            form = new MainForm(this);
            IntPtr unused = form.Handle; // 提前创建窗口句柄，便于后台优化完成后安全回到界面线程。
            if (lastResult != null) form.UpdateResult(lastResult);

            // 语言变化时刷新托盘菜单与悬停提示；主窗口和鸣谢弹窗由各自订阅刷新。
            LiteLoc.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();

            ticker = new System.Windows.Forms.Timer();
            ticker.Interval = 1000;
            ticker.Tick += delegate { OnTick(); };
            ticker.Start();

            if (!startMinimized) ShowMain();
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            ApplyLanguage();
        }

        // 把托盘图标提示与右键菜单换成当前语言。
        private void ApplyLanguage()
        {
            // NotifyIcon.Text 最多 63 个字符，这里的标题远低于上限。
            tray.Text = LiteLoc.T("app.title");
            openItem.Text = LiteLoc.T("tray.open");
            optItem.Text = LiteLoc.T("tray.optimizeNow");
            autoItem.Text = LiteLoc.T("tray.auto");
            festivalItem.Text = LiteLoc.T("tray.festival");
            exitItem.Text = LiteLoc.T("tray.exit");
        }

        // 打开与完整版共用的节日彩蛋设置窗口；保存后立即刷新主题、入口和托盘行为。
        public void OpenFestivalSettings()
        {
            FestivalOptions source = settings.Festival ?? new FestivalOptions();
            using (FestivalSettingsForm dlg = new FestivalSettingsForm(source, LiteLoc.IsEnglish))
            {
                IWin32Window owner = (form != null && !form.IsDisposed && form.Visible) ? (IWin32Window)form : null;
                if (dlg.ShowDialog(owner) == DialogResult.OK)
                {
                    settings.Festival = dlg.Result;
                    settings.Save();
                    if (form != null && !form.IsDisposed)
                    {
                        form.ApplyFestivalSettings();
                        form.RefreshFromSettings();
                    }
                    lastFestivalDay = DateTime.MinValue;
                }
            }
        }

        private void ShowHalloweenDialogIfNeeded()
        {
            if (festivalChecked || festivalDialog != null) return;
            FestivalOptions o = settings.Festival ?? new FestivalOptions();
            if (FestivalCalendar.Active(FestivalCalendar.Now, o) != FestivalKind.Halloween) return;
            string today = FestivalCalendar.Now.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.Equals(o.HalloweenDismissDate, today, StringComparison.Ordinal)) return;
            festivalChecked = true;
            festivalDialog = new FestivalDialog(LiteLoc.IsEnglish, SponsorDirectory.SponsorPage, o.HalloweenWhitelist,
                delegate
                {
                    settings.Festival.HalloweenDismissDate = today;
                    settings.Save();
                },
                delegate(string url)
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = url;
                        psi.UseShellExecute = true;
                        Process.Start(psi);
                    }
                    catch { }
                });
            festivalDialog.FormClosed += delegate { festivalDialog = null; };
            IWin32Window owner = (form != null && !form.IsDisposed && form.Visible) ? (IWin32Window)form : null;
            festivalDialog.Show(owner);
            festivalDialog.Activate();
        }

        // 切换界面语言：立即保存到 ini，并通过 LiteLoc 通知所有已创建的界面刷新。
        public void SetLanguage(string code)
        {
            string next = LiteLoc.Normalize(code);
            if (settings.Language == next && LiteLoc.Current == next) return;
            settings.Language = next;
            settings.Save();
            LiteLoc.SetLanguage(next);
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
            try { tray.ShowBalloonTip(2000, "MemOpt Lite", LiteLoc.T("tray.hidden"), ToolTipIcon.Info); } catch { }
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
                MessageBox.Show(form, LiteLoc.F("tray.startupFailed", ex.Message), "MemOpt Lite",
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
                            // 气泡按点击“立即优化”时的当前语言生成。
                            string msg = string.IsNullOrEmpty(r.Error)
                                ? LiteLoc.F("tray.optimizeDone", MemoryOptimizer.FormatSize(r.FreedBytes), r.ProcessCount)
                                : LiteLoc.F("tray.optimizeDoneError", r.Error);
                            tray.ShowBalloonTip(2500, "MemOpt Lite", msg, ToolTipIcon.Info);
                        }
                        catch { }
                    }
                });
            });
        }

        private void OnTick()
        {
            DateTime today = FestivalCalendar.Now.Date;
            if (today != lastFestivalDay)
            {
                lastFestivalDay = today;
                festivalChecked = false;
                if (form != null && !form.IsDisposed) form.ApplyFestivalSettings();
            }
            if (festivalDialog == null) ShowHalloweenDialogIfNeeded();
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
            LiteLoc.LanguageChanged -= OnLanguageChanged;
            try { ticker.Stop(); } catch { }
            try { tray.Visible = false; tray.Dispose(); } catch { }
            try { if (festivalDialog != null && !festivalDialog.IsDisposed) festivalDialog.Close(); } catch { }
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
