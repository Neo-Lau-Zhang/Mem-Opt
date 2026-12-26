using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using MemOpt.Shared;

namespace MemOpt
{
    // 托盘应用上下文是后台线程调度中心：保存配置、定时检查、启动优化并向界面分发结果。
    internal sealed class TrayAppContext : ApplicationContext
    {
        private Settings settings;
        private readonly NotifyIcon tray;
        private readonly System.Windows.Forms.Timer ticker;
        private readonly MainForm form;
        private readonly ToolStripMenuItem openItem;
        private readonly ToolStripMenuItem optItem;
        private readonly ToolStripMenuItem autoItem;
        private readonly ToolStripMenuItem pauseItem;
        private readonly ToolStripMenuItem historyItem;
        private readonly ToolStripMenuItem advancedItem;
        private readonly ToolStripMenuItem settingsItem;
        private readonly ToolStripMenuItem festivalItem;
        private readonly ToolStripMenuItem exitItem;
        private readonly object resultLock = new object();
        private OptimizationResult pendingResult;
        private OptimizationResult lastResult;
        private OptimizationTrigger pendingTrigger = OptimizationTrigger.Manual;
        private bool pendingManual;
        private int busy;
        private bool exiting;
        private bool balloonShown;
        // P1/P2 运行时状态
        private HistoryForm historyForm;
        private AdvancedForm advancedForm;
        private SettingsForm settingsForm;
        private FestivalDialog festivalDialog;
        private DateTime lastFestivalDay = DateTime.MinValue;
        private bool festivalChecked;
        private DateTime lowYieldUntilUtc = DateTime.MinValue;
        private int lowMemStreak = 0;
        private int lastDailyKey = -1;
        private int queuedTrigger = -1;
        private string pendingUpdateMessage = null;
        private bool updateChecked = false;
        private int tickCount = 0;
        private string lastBalloonTitle = "";
        private string lastBalloonText = "";
        private DateTime lastBalloonUtc = DateTime.MinValue;
        private string autoBlockReason = "";
        private DateTime lastTooltipUtc = DateTime.MinValue;
        private double lastUsedPercent = 0;
        private bool lastHighContrast = SystemInformation.HighContrast;
        private readonly HotkeyManager hotkeys;
        private string hotkeyStartupWarning = null;

        public TrayAppContext(bool startMinimized)
        {
            settings = Settings.Load();
            Loc.SetLanguage(settings.Language);
            settings.Save();

            string startupWarning = null;
            if (!settings.StartupInitialized)
            {
                try
                {
                    StartupManager.SetEnabled(true);
                    settings.StartupInitialized = true;
                    settings.Save();
                }
                catch (Exception ex)
                {
                    startupWarning = Loc.T("开机自启设置失败：") + ex.Message;
                }
            }

            tray = new NotifyIcon();
            tray.Icon = AppIcon.Get();
            tray.Text = Loc.T("MemOpt · 内存优化");

            ContextMenuStrip menu = new ContextMenuStrip();
            openItem = new ToolStripMenuItem(Loc.T("打开主界面"));
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.Click += delegate { ShowMain(); };
            optItem = new ToolStripMenuItem(Loc.T("立即优化"));
            optItem.Font = new Font(optItem.Font, FontStyle.Bold);
            optItem.Click += delegate { OptimizeNow(true); };
            autoItem = new ToolStripMenuItem(Loc.T("自动优化"));
            autoItem.Click += delegate { SetAutoOptimize(!settings.AutoOptimize); };
            pauseItem = new ToolStripMenuItem(Loc.T("暂停后台自动优化"));
            pauseItem.Click += delegate { SetAutoPaused(!settings.AutoPaused); };
            historyItem = new ToolStripMenuItem(Loc.T("优化历史与趋势…"));
            historyItem.Click += delegate { OpenHistory(); };
            advancedItem = new ToolStripMenuItem(Loc.T("高级与维护…"));
            advancedItem.Click += delegate { OpenAdvanced(); };
            settingsItem = new ToolStripMenuItem(Loc.T("设置…"));
            settingsItem.Click += delegate { OpenSettings(); };
            festivalItem = new ToolStripMenuItem(Loc.T("节日彩蛋…"));
            festivalItem.Click += delegate { OpenFestivalSettings(); };
            exitItem = new ToolStripMenuItem(Loc.T("退出"));
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.Add(openItem);
            menu.Items.Add(optItem);
            menu.Items.Add(autoItem);
            menu.Items.Add(pauseItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(historyItem);
            menu.Items.Add(advancedItem);
            menu.Items.Add(settingsItem);
            menu.Items.Add(festivalItem);
            festivalItem.Visible = false; // UI 中隐藏节日彩蛋入口
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);
            menu.Opening += delegate
            {
                autoItem.Checked = settings.AutoOptimize;
                pauseItem.Checked = settings.AutoPaused;
                pauseItem.Enabled = settings.AutoOptimize;
                pauseItem.Text = Loc.T(settings.AutoPaused ? "恢复后台自动优化" : "暂停后台自动优化");
            };
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += delegate { ShowMain(); };
            tray.Visible = true;

            form = new MainForm(this);
            Loc.Apply(form);
            form.RefreshLanguage();
            if (!startMinimized) ShowMain();

            // 全局快捷键：隐藏窗口接收 WM_HOTKEY，主界面未打开时同样有效。
            hotkeys = new HotkeyManager();
            hotkeys.OptimizePressed += delegate { OptimizeNow(true); };
            hotkeys.PausePressed += delegate { ToggleAutoPaused(); };

            ticker = new System.Windows.Forms.Timer();
            ticker.Interval = 1000;
            ticker.Tick += OnTick;
            ticker.Start();

            // 锁屏/解锁与睡眠唤醒事件：只设置待处理触发标志，统一在 UI 定时器中执行。
            try { SystemEvents.SessionSwitch += OnSessionSwitch; } catch { }
            try { SystemEvents.PowerModeChanged += OnPowerModeChanged; } catch { }

            hotkeyStartupWarning = ApplyHotkeys();
            if (startupWarning != null)
            {
                Notify("MemOpt 开机自启未启用", startupWarning, true);
            }
            else if (!string.IsNullOrEmpty(hotkeyStartupWarning))
            {
                Notify("快捷键注册失败：", hotkeyStartupWarning, false);
            }
            else if (!string.IsNullOrEmpty(LastHotkeyNotice))
            {
                Notify("快捷键已自动调整：", LastHotkeyNotice, false);
            }
        }

        public Settings Settings { get { return settings; } }
        public bool Exiting { get { return exiting; } }
        public OptimizationResult LastResult { get { return lastResult; } }
        public string AutoBlockReason { get { return autoBlockReason; } }
        public new MainForm MainForm { get { return form; } }

        // 注册或注销全局快捷键，返回错误文本（成功为 null）。
        // 失败时保留之前可用的组合，并把设置中的值还原为仍然生效的快捷键。
        public string LastHotkeyNotice { get; private set; }

        public string ApplyHotkeys()
        {
            if (hotkeys == null) return null;
            LastHotkeyNotice = null;
            if (!settings.HotkeysEnabled)
            {
                hotkeys.UnregisterAll();
                return null;
            }
            string error;
            bool ok = hotkeys.Register(settings.HotkeyOptimize, settings.HotkeyPause, out error);
            if (!ok)
            {
                // 沿用旧版默认组合时，如果 Ctrl+Alt+O / Ctrl+Alt+P 被其他程序占用（1409），
                // 自动改用更少冲突的 Ctrl+Alt+Shift+O / Ctrl+Alt+Shift+P，避免用户被弹窗卡住。
                string altOpt = string.Equals(settings.HotkeyOptimize, "Ctrl+Alt+O", StringComparison.OrdinalIgnoreCase) ? "Ctrl+Alt+Shift+O" : settings.HotkeyOptimize;
                string altPause = string.Equals(settings.HotkeyPause, "Ctrl+Alt+P", StringComparison.OrdinalIgnoreCase) ? "Ctrl+Alt+Shift+P" : settings.HotkeyPause;
                bool usesLegacyDefault = !string.Equals(altOpt, settings.HotkeyOptimize, StringComparison.OrdinalIgnoreCase) ||
                                         !string.Equals(altPause, settings.HotkeyPause, StringComparison.OrdinalIgnoreCase);
                if (usesLegacyDefault)
                {
                    string altError;
                    if (hotkeys.Register(altOpt, altPause, out altError))
                    {
                        settings.HotkeyOptimize = hotkeys.ActiveOptimize;
                        settings.HotkeyPause = hotkeys.ActivePause;
                        settings.Save();
                        LastHotkeyNotice = Loc.T("默认快捷键被其他程序占用，已自动改用 ") + altOpt + " / " + altPause + Loc.T("。");
                        return null;
                    }
                }
                bool changed = false;
                if (!string.IsNullOrEmpty(hotkeys.ActiveOptimize) && settings.HotkeyOptimize != hotkeys.ActiveOptimize)
                {
                    settings.HotkeyOptimize = hotkeys.ActiveOptimize;
                    changed = true;
                }
                if (!string.IsNullOrEmpty(hotkeys.ActivePause) && settings.HotkeyPause != hotkeys.ActivePause)
                {
                    settings.HotkeyPause = hotkeys.ActivePause;
                    changed = true;
                }
                if (changed) settings.Save();
                return error;
            }
            return null;
        }

        public void SetLanguage(string code)
        {
            settings.Language = code;
            settings.Save();
            Loc.SetLanguage(code);
            ApplyLanguage();
        }

        public void ApplyLanguage()
        {
            try
            {
                tray.Text = Loc.T("MemOpt · 内存优化");
                openItem.Text = Loc.T("打开主界面");
                optItem.Text = Loc.T("立即优化");
                autoItem.Text = Loc.T("自动优化");
                pauseItem.Text = Loc.T(settings.AutoPaused ? "恢复后台自动优化" : "暂停后台自动优化");
                historyItem.Text = Loc.T("优化历史与趋势…");
                advancedItem.Text = Loc.T("高级与维护…");
                settingsItem.Text = Loc.T("设置…");
                festivalItem.Text = Loc.T("节日彩蛋…");
                exitItem.Text = Loc.T("退出");
                if (form != null && !form.IsDisposed) form.RefreshLanguage();
                if (advancedForm != null && !advancedForm.IsDisposed) advancedForm.RefreshLanguage();
                if (historyForm != null && !historyForm.IsDisposed) historyForm.RefreshLanguage();
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.RefreshLanguage();
                lastTooltipUtc = DateTime.MinValue;
                UpdateTooltip();
            }
            catch { }
        }

        // 从磁盘重新加载配置（用于“恢复配置”/高级窗口应用）：外观、语言、快捷键与摘要立即刷新。
        public void ReloadSettings()
        {
            try
            {
                Settings fresh = Settings.Load();
                settings = fresh;
                settings.Save();
                Loc.SetLanguage(settings.Language);
                ApplyLanguage();
                string hkErr = ApplyHotkeys();
                if (form != null && !form.IsDisposed)
                {
                    form.ApplyViewSettings();
                    form.RefreshAutoCheckbox();
                }
                if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.ReloadFromSettings();
                if (!string.IsNullOrEmpty(hkErr)) Notify("快捷键注册失败：", hkErr, false);
            }
            catch { }
        }

        public void ShowMain()
        {
            if (form == null || form.IsDisposed) return;
            if (!form.Visible) form.Show();
            if (form.WindowState == FormWindowState.Minimized) form.WindowState = FormWindowState.Normal;
            form.Activate();
            form.BringToFront();
        }

        public void OpenHistory()
        {
            if (historyForm != null && !historyForm.IsDisposed)
            {
                historyForm.ReloadHistory();
                historyForm.Activate();
                historyForm.BringToFront();
                return;
            }
            historyForm = new HistoryForm(this);
            historyForm.FormClosed += delegate { historyForm = null; };
            historyForm.Show();
            historyForm.Activate();
        }

        public void OpenAdvanced()
        {
            if (advancedForm != null && !advancedForm.IsDisposed)
            {
                advancedForm.Activate();
                advancedForm.BringToFront();
                return;
            }
            advancedForm = new AdvancedForm(this);
            advancedForm.FormClosed += delegate
            {
                advancedForm = null;
                if (form != null && !form.IsDisposed)
                {
                    form.ApplyViewSettings();
                    form.RefreshAutoCheckbox();
                }
            };
            advancedForm.Show();
            advancedForm.Activate();
        }

        public void OpenSettings()
        {
            if (settingsForm != null && !settingsForm.IsDisposed)
            {
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
                settingsForm.BringToFront();
                return;
            }
            settingsForm = new SettingsForm(this, form);
            settingsForm.FormClosed += delegate
            {
                settingsForm = null;
                if (form != null && !form.IsDisposed)
                {
                    form.ApplyViewSettings();
                    form.RefreshAutoCheckbox();
                }
            };
            settingsForm.Show();
            settingsForm.Activate();
        }

        /// <summary>打开共享的节日彩蛋设置窗口；应用后立即刷新所有界面与托盘行为。</summary>
        public void OpenFestivalSettings()
        {
            FestivalOptions source = settings.Festival ?? new FestivalOptions();
            using (FestivalSettingsForm dlg = new FestivalSettingsForm(source, Loc.English))
            {
                IWin32Window owner = (form != null && !form.IsDisposed && form.Visible) ? (IWin32Window)form : null;
                if (dlg.ShowDialog(owner) == DialogResult.OK)
                {
                    settings.Festival = dlg.Result;
                    settings.Save();
                    RefreshFestivalViews();
                }
            }
        }

        private void RefreshFestivalViews()
        {
            if (form != null && !form.IsDisposed) form.ApplyViewSettings();
            if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.ReloadFromSettings();
            lastFestivalDay = DateTime.MinValue;
        }

        private void ShowHalloweenDialogIfNeeded()
        {
            if (festivalChecked || festivalDialog != null) return;
            FestivalOptions o = settings.Festival ?? new FestivalOptions();
            if (FestivalCalendar.Active(FestivalCalendar.Now, o) != FestivalKind.Halloween) return;
            string today = FestivalCalendar.Now.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (string.Equals(o.HalloweenDismissDate, today, StringComparison.Ordinal)) return;
            festivalChecked = true;
            festivalDialog = new FestivalDialog(Loc.English, "https://afdian.com/a/Neo_L_Z", o.HalloweenWhitelist,
                delegate
                {
                    settings.Festival.HalloweenDismissDate = today;
                    settings.Save();
                },
                delegate(string url)
                {
                    try { System.Diagnostics.Process.Start(url); } catch { }
                });
            festivalDialog.FormClosed += delegate { festivalDialog = null; };
            IWin32Window owner = (form != null && !form.IsDisposed && form.Visible) ? (IWin32Window)form : null;
            festivalDialog.Show(owner);
            festivalDialog.Activate();
        }

        public void SetAutoOptimize(bool value)
        {
            settings.AutoOptimize = value;
            settings.Save();
            if (form != null && !form.IsDisposed) form.RefreshAutoCheckbox();
            UpdateTooltip();
        }

        public void SetAutoPaused(bool paused)
        {
            settings.AutoPaused = paused;
            settings.Save();
            if (form != null && !form.IsDisposed) form.RefreshAutoCheckbox();
            UpdateTooltip();
            Notify(paused ? "已暂停后台自动优化" : "已恢复后台自动优化", paused ? "手动优化、锁屏/唤醒和每日计划仍会按需执行。" : "自动优化已重新启用。", true);
        }

        public void ToggleAutoPaused()
        {
            bool paused = !settings.AutoPaused;
            settings.AutoPaused = paused;
            settings.Save();
            if (form != null && !form.IsDisposed) form.RefreshAutoCheckbox();
            UpdateTooltip();
            Notify("全局快捷键", paused ? "已暂停后台自动优化。" : "已恢复后台自动优化。", true);
        }

        // 兼容旧调用：manual=true 表示用户手动触发，false 表示阈值自动触发。
        public bool OptimizeNow(bool manual)
        {
            return OptimizeNowWithTrigger(manual ? OptimizationTrigger.Manual : OptimizationTrigger.ThresholdAuto);
        }

        public bool OptimizeNowWithTrigger(OptimizationTrigger trigger)
        {
            if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) return false;
            pendingTrigger = trigger;
            pendingManual = trigger == OptimizationTrigger.Manual;
            if (pendingManual && form != null && !form.IsDisposed)
            {
                form.SetBusy(true);
            }
            string[] exclusions = MemoryOptimizer.ParseExclusions(settings.Exclusions);
            int minMb = settings.MinProcessMB;
            bool admin = settings.AdminFeatures;
            List<ProcessRule> rules = PresetStore.ParseRules(settings.ProcessRules);
            bool protectForeground = trigger != OptimizationTrigger.Manual && settings.ForegroundProtectionEnabled;
            int foregroundPid = protectForeground ? SystemGuard.ForegroundProcessId() : 0;
            ThreadPool.QueueUserWorkItem(delegate
            {
                OptimizationResult r;
                try
                {
                    r = MemoryOptimizer.Optimize(minMb, admin, exclusions, trigger, rules, protectForeground, foregroundPid);
                }
                catch (Exception ex)
                {
                    r = new OptimizationResult();
                    r.Error = ex.Message;
                    r.Time = DateTime.Now;
                    r.Trigger = trigger;
                }
                lock (resultLock) { pendingResult = r; }
                Interlocked.Exchange(ref busy, 0);
            });
            return true;
        }

        private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
        {
            try
            {
                if (e.Reason == SessionSwitchReason.SessionLock && settings.ScheduleOnLock)
                {
                    Interlocked.Exchange(ref queuedTrigger, (int)OptimizationTrigger.LockSchedule);
                }
                else if (e.Reason == SessionSwitchReason.SessionUnlock && settings.ScheduleOnWake)
                {
                    Interlocked.Exchange(ref queuedTrigger, (int)OptimizationTrigger.WakeSchedule);
                }
            }
            catch { }
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            try
            {
                if (e.Mode == PowerModes.Resume && settings.ScheduleOnWake)
                {
                    Interlocked.Exchange(ref queuedTrigger, (int)OptimizationTrigger.WakeSchedule);
                }
            }
            catch { }
        }

        private void OnTick(object sender, EventArgs e)
        {
            try
            {
                tickCount++;
                DateTime festivalToday = FestivalCalendar.Now.Date;
                if (festivalToday != lastFestivalDay)
                {
                    lastFestivalDay = festivalToday;
                    festivalChecked = false;
                    if (form != null && !form.IsDisposed) form.RefreshFestivalDate();
                }
                if (tickCount >= 2) ShowHalloweenDialogIfNeeded();
                // 跟随 Windows 高对比度切换：系统开关变化后自动刷新主界面与高级窗口。
                bool hcNow = SystemInformation.HighContrast;
                if (hcNow != lastHighContrast)
                {
                    lastHighContrast = hcNow;
                    if (settings.FollowHighContrast)
                    {
                        if (form != null && !form.IsDisposed) form.ApplyViewSettings();
                        if (advancedForm != null && !advancedForm.IsDisposed) advancedForm.RefreshSelfPalette();
                        if (historyForm != null && !historyForm.IsDisposed) historyForm.RefreshLanguage();
                    }
                }
                OptimizationResult r = null;
                lock (resultLock)
                {
                    if (pendingResult != null)
                    {
                        r = pendingResult;
                        pendingResult = null;
                    }
                }
                if (r != null) HandleResult(r);

                MemStatus st = MemoryOptimizer.GetStatus();
                lastUsedPercent = st.UsedPercent;
                if (form != null && !form.IsDisposed) form.UpdateStats(st);
                UpdateTooltip();

                if (!updateChecked && tickCount == 12 && settings.UpdateCheckOnStartup
                    && !string.IsNullOrEmpty(settings.UpdateRepoUrl))
                {
                    updateChecked = true;
                    string repo = settings.UpdateRepoUrl;
                    ThreadPool.QueueUserWorkItem(delegate { pendingUpdateMessage = UpdateChecker.Check(repo); });
                }
                if (pendingUpdateMessage != null)
                {
                    string msg = pendingUpdateMessage;
                    pendingUpdateMessage = null;
                    if ((msg.StartsWith("发现新版本") || msg.StartsWith("New version")) && settings.NotifyPolicy != NotificationPolicy.Off)
                    {
                        Notify("MemOpt 更新", msg, true);
                    }
                }

                if (busy != 0) return;

                string blockReason = SystemGuard.AutoBlockReason(settings) ?? "";
                autoBlockReason = blockReason;
                // 暂停只阻止后台阈值/低内存触发；手动、锁屏/唤醒和每日计划仍可用。
                string schedBlock = blockReason == "自动优化已暂停" ? "" : blockReason;

                // 锁屏/唤醒队列：遇到全屏、免打扰或用户正在操作时保留队列，稍后空闲再自动执行。
                int q = Interlocked.Exchange(ref queuedTrigger, -1);
                if (q >= 0)
                {
                    if (schedBlock.Length == 0)
                    {
                        OptimizeNowWithTrigger((OptimizationTrigger)q);
                        return;
                    }
                    Interlocked.CompareExchange(ref queuedTrigger, q, -1);
                }

                DateTime nowLocal = DateTime.Now;
                // 每日定时计划：在计划时间前后 30 分钟内每天最多触发一次；受活动/全屏/免打扰保护。
                if (settings.ScheduleDailyEnabled)
                {
                    int key = nowLocal.Year * 1000 + nowLocal.DayOfYear;
                    int nowMin = nowLocal.Hour * 60 + nowLocal.Minute;
                    int diff = nowMin - settings.ScheduleDailyMinute;
                    if (diff < 0) diff += 1440;
                    if (lastDailyKey != key && diff <= 30 && schedBlock.Length == 0)
                    {
                        lastDailyKey = key;
                        if (OptimizeNowWithTrigger(OptimizationTrigger.DailySchedule)) return;
                    }
                    if (lastDailyKey == -1 && nowMin > settings.ScheduleDailyMinute + 30)
                    {
                        // 今天错过时间窗口，不再补执行。
                        lastDailyKey = key;
                    }
                }

                // 持续低内存保护：连续达到阈值达到设定秒数后触发，并受暂停、全屏/活动/免打扰保护与冷却时间限制。
                if (settings.LowMemoryEnabled)
                {
                    if (blockReason.Length == 0 && st.UsedPercent >= settings.LowMemoryThresholdPercent) lowMemStreak++;
                    else if (blockReason.Length == 0) lowMemStreak = 0;
                    DateTime lastLow = settings.LastLowMemoryUtc;
                    bool cooled = lastLow == DateTime.MinValue || (DateTime.UtcNow - lastLow).TotalMinutes >= settings.LowMemoryCooldownMinutes;
                    if (blockReason.Length == 0 && lowMemStreak >= Math.Max(1, settings.LowMemorySustainSeconds) && cooled)
                    {
                        lowMemStreak = 0;
                        if (OptimizeNowWithTrigger(OptimizationTrigger.LowMemory)) return;
                    }
                }
                else
                {
                    lowMemStreak = 0;
                }

                // 自动模式：开关开启、未暂停、没有后台任务、内存超阈值且距上次优化足够久。
                if (settings.AutoOptimize && !settings.AutoPaused)
                {
                    DateTime last = settings.LastOptimizeUtc;
                    TimeSpan since = last == DateTime.MinValue ? TimeSpan.MaxValue : DateTime.UtcNow - last;
                    if (st.UsedPercent >= settings.ThresholdPercent && since.TotalMinutes >= settings.IntervalMinutes)
                    {
                        autoBlockReason = SystemGuard.AutoBlockReason(settings) ?? "";
                        if (autoBlockReason.Length > 0) return;
                        if (DateTime.UtcNow < lowYieldUntilUtc) return;
                        OptimizeNowWithTrigger(OptimizationTrigger.ThresholdAuto);
                    }
                }
            }
            catch
            {
                // 定时器回调中吞掉异常，避免后台程序崩溃
            }
        }

        private void UpdateTooltip()
        {
            DateTime now = DateTime.UtcNow;
            if ((now - lastTooltipUtc).TotalSeconds < 0.5 || tray == null) return;
            lastTooltipUtc = now;
            string state;
            if (settings.AutoPaused) state = Loc.T("自动已暂停");
            else if (!settings.AutoOptimize) state = Loc.T("自动关闭");
            else state = Loc.T("自动开启");
            string text = Loc.Fmt("MemOpt · 内存 {0:0}% · {1}", lastUsedPercent, state);
            try { tray.Text = text.Length > 63 ? text.Substring(0, 63) : text; } catch { }
        }

        private void HandleResult(OptimizationResult r)
        {
            lastResult = r;
            settings.LastOptimizeUtc = DateTime.UtcNow;
            if (r.Trigger == OptimizationTrigger.LowMemory)
            {
                settings.LastLowMemoryUtcTicks = r.Time.ToUniversalTime().Ticks;
            }
            settings.Save();
            try { HistoryStore.Append(HistoryStore.FromResult(r)); } catch { }

            int threshold = Math.Max(1, settings.NotifyThresholdMB);
            if (string.IsNullOrEmpty(r.Error) && r.Trigger != OptimizationTrigger.Manual)
            {
                // 短时低收益时自动延长冷却时间（默认 2 倍间隔），避免频繁无意义优化。
                if (r.FreedBytes < 32L * 1024L * 1024L)
                {
                    lowYieldUntilUtc = DateTime.UtcNow.AddMinutes(Math.Max(1, settings.IntervalMinutes * 2));
                }
                else
                {
                    lowYieldUntilUtc = DateTime.MinValue;
                }
            }

            bool manual = pendingManual;
            if (form != null && !form.IsDisposed)
            {
                form.SetBusy(false);
                form.UpdateResult(r);
                form.RefreshAutoCheckbox();
            }

            NotificationPolicy policy = settings.NotifyPolicy;
            if (!string.IsNullOrEmpty(r.Error))
            {
                if (policy != NotificationPolicy.Off)
                {
                    Notify("内存优化失败", r.Error, true);
                }
                return;
            }
            if (manual)
            {
                if (policy == NotificationPolicy.All || policy == NotificationPolicy.Important)
                {
                    Notify("内存优化完成", Loc.Fmt("释放 {0} 内存，处理 {1} 个进程，失败 {2} 个，耗时 {3:0} ms。",
                        MemoryOptimizer.FormatSize(r.FreedBytes), r.ProcessCount, r.FailedCount, r.DurationMs), true);
                }
            }
            else if (policy == NotificationPolicy.All
                || (policy == NotificationPolicy.Important && r.FreedBytes >= (long)threshold * 1024L * 1024L))
            {
                Notify("自动内存优化", Loc.Fmt("{0}：释放 {1}，处理 {2} 个进程。",
                    HistoryEntry.TriggerLabel(r.Trigger), MemoryOptimizer.FormatSize(r.FreedBytes), r.ProcessCount), true);
            }
        }

        public void NotifyMinimizedToTray()
        {
            if (balloonShown) return;
            balloonShown = true;
            Notify("MemOpt 仍在后台运行", "程序已隐藏到系统托盘，双击或右键托盘图标可打开菜单。", true);
        }

        private void Notify(string titleKey, string text, bool respectPolicy)
        {
            try
            {
                if (respectPolicy && settings != null)
                {
                    if (settings.NotifyPolicy == NotificationPolicy.Off) return;
                    // 夜间免打扰：自动优化、更新与普通提示都保持安静。
                    if (SystemGuard.IsQuietHours(settings)) return;
                }
                string title = Loc.T(titleKey);
                string body = Loc.T(text);
                // 相同内容 30 秒内只提示一次，避免短时间内重复打扰。
                if (lastBalloonTitle == title && lastBalloonText == body && (DateTime.UtcNow - lastBalloonUtc).TotalSeconds < 30) return;
                lastBalloonTitle = title;
                lastBalloonText = body;
                lastBalloonUtc = DateTime.UtcNow;
                tray.BalloonTipTitle = title;
                tray.BalloonTipText = body;
                tray.BalloonTipIcon = (title.IndexOf("失败", StringComparison.Ordinal) >= 0
                    || title.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0) ? ToolTipIcon.Error : ToolTipIcon.Info;
                tray.ShowBalloonTip(3500);
            }
            catch { }
        }

        public void ExitApp()
        {
            exiting = true;
            try { SystemEvents.SessionSwitch -= OnSessionSwitch; } catch { }
            try { SystemEvents.PowerModeChanged -= OnPowerModeChanged; } catch { }
            try { ticker.Stop(); } catch { }
            try { if (hotkeys != null) hotkeys.Dispose(); } catch { }
            try { settings.Save(); } catch { }
            try { if (historyForm != null && !historyForm.IsDisposed) historyForm.Close(); } catch { }
            try { if (advancedForm != null && !advancedForm.IsDisposed) advancedForm.Close(); } catch { }
            try { if (settingsForm != null && !settingsForm.IsDisposed) settingsForm.Close(); } catch { }
            try { if (festivalDialog != null && !festivalDialog.IsDisposed) festivalDialog.Close(); } catch { }
            try
            {
                tray.Visible = false;
                tray.Dispose();
            }
            catch { }
            try
            {
                if (form != null && !form.IsDisposed) form.Dispose();
            }
            catch { }
            ExitThread();
        }
    }
}
