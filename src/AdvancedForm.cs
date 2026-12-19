using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace MemOpt
{
    // 高级与维护：预设、排除列表、活动保护、定时计划、通知策略、更新与诊断工具。
    internal sealed class AdvancedForm : Form, IMessageFilter
    {
        private readonly TrayAppContext ctx;
        private ThemePalette pal;
        private readonly Panel scroll;
        private readonly Panel content;
        private readonly Timer scrollTimer;
        private float scrollOffset;
        private float scrollTarget;
        private readonly Label lblStatus;
        private readonly TextBox txtExclusions;
        private readonly SoftCheckBox chkGuardIdle;
        private readonly SoftNumeric numIdle;
        private readonly SoftCheckBox chkGuardFs;
        private readonly SoftCheckBox chkPause;
        private readonly SoftCheckBox chkLowEnabled;
        private readonly SoftNumeric numLowPct;
        private readonly SoftNumeric numLowSustain;
        private readonly SoftNumeric numLowCooldown;
        private readonly SoftCheckBox chkDaily;
        private readonly TextBox txtTime;
        private readonly SoftCheckBox chkLock;
        private readonly SoftCheckBox chkWake;
        private readonly ComboBox cmbPolicy;
        private readonly SoftNumeric numNotifyMB;
        private readonly SoftCheckBox chkHighContrast;
        private readonly TextBox txtRepo;
        private readonly SoftCheckBox chkUpdateStartup;
        private readonly Label lblUpdate;
        private readonly TextBox txtLog;
        private readonly Label lblPreset;
        private readonly SoftButton[] presetButtons = new SoftButton[4];
        private readonly SoftCheckBox chkHotkeys;
        private readonly TextBox txtHotkeyOptimize;
        private readonly TextBox txtHotkeyPause;
        private readonly SoftCheckBox chkQuiet;
        private readonly SoftNumeric numQuietStartH;
        private readonly SoftNumeric numQuietStartM;
        private readonly SoftNumeric numQuietEndH;
        private readonly SoftNumeric numQuietEndM;
        private readonly TextBox txtRules;
        private readonly SoftCheckBox chkForeground;
        private readonly ComboBox cmbCustomPresets;
        private readonly TextBox txtPresetName;
        private readonly SoftButton btnApplyCustom;
        private readonly SoftButton btnDeleteCustom;
        private readonly SoftButton btnSaveCustom;

        public AdvancedForm(TrayAppContext context)
        {
            ctx = context;
            pal = ThemePalette.ForSettings(ctx.Settings);
            Text = "MemOpt · 高级与维护";
            ClientSize = Sz(720, 680);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = pal.BackgroundBottom;
            ForeColor = pal.TextPrimary;
            Font = UIFont(9F, FontStyle.Regular);
            try { Icon = AppIcon.Get(); } catch { }

            Label title = Lbl(this, "高级与维护", 24, 12, 320, 30, 15F, FontStyle.Bold, pal.TextPrimary);
            Label sub = Lbl(this, "预设、排除规则、保护策略与诊断工具。修改后点击左下角“应用”保存。", 24, 44, 650, 20, 8.5F, FontStyle.Regular, pal.TextSecondary);

            // 使用自定义的平滑滚动：WinForms 自带的 AutoScroll 在卡片和透明标签很多时，
            // 连续滚轮会触发大量窗口重绘和重排造成卡顿；这里只移动一个内容面板并按帧节流重绘。
            scroll = new Panel();
            scroll.Location = P(0, 70);
            scroll.Size = Sz(720, 546);
            scroll.AutoScroll = false;
            scroll.BackColor = pal.BackgroundBottom;
            scroll.Paint += PaintScrollBar;
            content = new Panel();
            content.Location = new Point(0, 0);
            content.Size = Sz(720, 2200);
            content.BackColor = pal.BackgroundBottom;
            scroll.Controls.Add(content);
            Controls.Add(scroll);
            scrollTimer = new Timer();
            scrollTimer.Interval = 15;
            scrollTimer.Tick += delegate { OnScrollTick(); };
            Application.AddMessageFilter(this);

            // 1. 优化预设
            Panel c1 = Card(20, 8, 664, 126);
            SectionTitle(c1, "优化预设", "一键切换策略；只修改阈值/间隔/最小工作集，不覆盖排除列表和外观。");
            lblPreset = Lbl(c1, "", 460, 8, 190, 24, 8.5F, FontStyle.Regular, pal.TextSecondary);
            lblPreset.TextAlign = ContentAlignment.MiddleRight;
            string[] names = new string[] { "均衡", "游戏", "办公", "低内存" };
            OptimizationPreset[] presets = new OptimizationPreset[] { OptimizationPreset.Balanced, OptimizationPreset.Gaming, OptimizationPreset.Work, OptimizationPreset.LowMemory };
            for (int i = 0; i < 4; i++)
            {
                presetButtons[i] = Btn(c1, names[i], 16 + i * 160, 56, 144, 38, SoftButtonKind.Secondary);
                OptimizationPreset p = presets[i];
                presetButtons[i].Click += delegate { ApplyPresetAndSave(p); };
            }

            // 2. 进程排除列表
            Panel c2 = Card(20, 146, 664, 140);
            SectionTitle(c2, "进程排除列表", "进程名用分号或换行分隔，例如 chrome;game.exe；无需写 .exe，重复项会自动清理。");
            txtExclusions = new TextBox();
            txtExclusions.Multiline = true;
            txtExclusions.ScrollBars = ScrollBars.Vertical;
            txtExclusions.Location = P(16, 62);
            txtExclusions.Size = Sz(632, 62);
            txtExclusions.BackColor = pal.FieldFill;
            txtExclusions.ForeColor = pal.TextPrimary;
            txtExclusions.BorderStyle = BorderStyle.FixedSingle;
            txtExclusions.Font = UIFont(9F, FontStyle.Regular);
            c2.Controls.Add(txtExclusions);

            // 3. 活动保护与低内存保护
            Panel c3 = Card(20, 298, 664, 252);
            SectionTitle(c3, "活动保护与低内存保护", "避免在游戏、全屏演示或用户正在操作时自动优化；手动优化不受影响。");
            chkGuardIdle = Chk(c3, "用户正在操作时延迟自动优化，空闲达到", 16, 58, 360);
            numIdle = Num(c3, 384, 54, 76, 0, 86400, 60);
            Lbl(c3, "秒（0 关闭）", 470, 58, 170, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            chkGuardFs = Chk(c3, "检测到全屏游戏、视频全屏或演示模式时暂停自动优化", 16, 92, 610);
            chkPause = Chk(c3, "暂停所有后台自动优化（手动优化、锁屏/唤醒与每日计划仍可用）", 16, 126, 630);
            Label l2 = Lbl(c3, "持续低内存保护", 16, 164, 180, 22, 9F, FontStyle.Bold, pal.TextPrimary);
            chkLowEnabled = Chk(c3, "内存占用持续超过", 16, 196, 150);
            numLowPct = Num(c3, 164, 192, 70, 50, 99, 90);
            Lbl(c3, "% 达", 242, 196, 46, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numLowSustain = Num(c3, 292, 192, 72, 5, 3600, 60);
            Lbl(c3, "秒后优化，冷却", 372, 196, 100, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numLowCooldown = Num(c3, 486, 192, 72, 1, 1440, 30);
            Lbl(c3, "分钟", 566, 196, 60, 24, 9F, FontStyle.Regular, pal.TextSecondary);

            // 4. 定时计划
            Panel c4 = Card(20, 562, 664, 154);
            SectionTitle(c4, "定时计划与场景触发", "计划任务和场景触发属于自动优化；暂停后仍会按这些规则执行。");
            chkDaily = Chk(c4, "每日定时优化，时间 (24 小时制 HH:mm)", 16, 58, 340);
            txtTime = new TextBox();
            txtTime.Location = P(360, 54);
            txtTime.Size = Sz(84, 28);
            txtTime.TextAlign = HorizontalAlignment.Center;
            txtTime.BackColor = pal.FieldFill;
            txtTime.ForeColor = pal.TextPrimary;
            txtTime.BorderStyle = BorderStyle.FixedSingle;
            txtTime.Font = UIFont(9F, FontStyle.Regular);
            c4.Controls.Add(txtTime);
            chkLock = Chk(c4, "锁屏时触发一次优化", 16, 92, 260);
            chkWake = Chk(c4, "解锁或从睡眠唤醒后触发一次优化", 300, 92, 330);

            // 5. 通知
            Panel c5 = Card(20, 728, 664, 112);
            SectionTitle(c5, "结果通知", "控制托盘气泡提示；任何策略下都不会弹出全屏窗口。");
            cmbPolicy = new ComboBox();
            cmbPolicy.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbPolicy.Location = P(16, 60);
            cmbPolicy.Size = Sz(220, 28);
            cmbPolicy.BackColor = pal.FieldFill;
            cmbPolicy.ForeColor = pal.TextPrimary;
            cmbPolicy.Font = UIFont(9F, FontStyle.Regular);
            cmbPolicy.Items.AddRange(new object[] { "关闭通知", "仅错误", "重要结果（推荐）", "全部结果" });
            c5.Controls.Add(cmbPolicy);
            Lbl(c5, "自动优化释放达到", 252, 62, 150, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numNotifyMB = Num(c5, 400, 58, 90, 1, 102400, 128);
            Lbl(c5, "MB 时通知", 500, 62, 120, 24, 9F, FontStyle.Regular, pal.TextSecondary);

            // 6. 外观辅助、更新与系统
            Panel c6 = Card(20, 852, 664, 226);
            SectionTitle(c6, "外观辅助、更新与系统", "更新检查只读取 GitHub Releases 最新 tag 并提示，不会自动下载或执行任何文件。");
            chkHighContrast = Chk(c6, "跟随 Windows 高对比度主题（开启系统高对比度时自动切换为高对比配色）", 16, 56, 630);
            Lbl(c6, "GitHub 仓库（owner/repo 或 Releases 链接）", 16, 90, 330, 22, 9F, FontStyle.Regular, pal.TextSecondary);
            txtRepo = new TextBox();
            txtRepo.Location = P(16, 116);
            txtRepo.Size = Sz(410, 28);
            txtRepo.BackColor = pal.FieldFill;
            txtRepo.ForeColor = pal.TextPrimary;
            txtRepo.BorderStyle = BorderStyle.FixedSingle;
            txtRepo.Font = UIFont(9F, FontStyle.Regular);
            c6.Controls.Add(txtRepo);
            chkUpdateStartup = Chk(c6, "启动后静默检查更新（仅在有新版本时气泡提示）", 16, 154, 620);
            SoftButton btnCheckUpdate = Btn(c6, "检查更新", 16, 184, 112, 34, SoftButtonKind.Secondary);
            lblUpdate = Lbl(c6, "填写仓库后可检查更新", 140, 184, 508, 34, 8.5F, FontStyle.Regular, pal.TextSecondary);
            btnCheckUpdate.Click += delegate { CheckUpdate(); };

            // 7. 维护
            Panel c7 = Card(20, 1090, 664, 290);
            SectionTitle(c7, "系统维护与故障诊断", "配置备份/恢复只作用于 MemOptSetting.ini；诊断报告不包含进程命令行、用户名或排除列表之外的路径。");
            SoftButton btnSelfTest = Btn(c7, "一键自检", 16, 56, 112, 34, SoftButtonKind.Secondary);
            SoftButton btnRepair = Btn(c7, "修复配置", 140, 56, 112, 34, SoftButtonKind.Secondary);
            SoftButton btnExportDiag = Btn(c7, "导出诊断报告", 264, 56, 124, 34, SoftButtonKind.Secondary);
            SoftButton btnBackup = Btn(c7, "备份配置", 16, 98, 112, 34, SoftButtonKind.Secondary);
            SoftButton btnRestore = Btn(c7, "恢复配置", 140, 98, 112, 34, SoftButtonKind.Secondary);
            SoftButton btnOpenData = Btn(c7, "打开数据目录", 264, 98, 124, 34, SoftButtonKind.Secondary);
            SoftButton btnAdvice = Btn(c7, "采用推荐策略", 16, 140, 132, 34, SoftButtonKind.Secondary);
            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Location = P(16, 186);
            txtLog.Size = Sz(632, 88);
            txtLog.BackColor = pal.CardFillAlt;
            txtLog.ForeColor = pal.TextPrimary;
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            txtLog.Font = UIFont(8.5F, FontStyle.Regular);
            c7.Controls.Add(txtLog);

            btnSelfTest.Click += delegate { RunSelfTest(); };
            btnRepair.Click += delegate { RepairConfig(); };
            btnExportDiag.Click += delegate { ExportDiag(); };
            btnBackup.Click += delegate { BackupConfig(); };
            btnRestore.Click += delegate { RestoreConfig(); };
            btnOpenData.Click += delegate { OpenDataDir(); };
            btnAdvice.Click += delegate { ApplyAdvice(); };

            // 8. 全局快捷键
            Panel c8 = Card(20, 1396, 664, 160);
            SectionTitle(c8, "全局快捷键", "全局快捷键在所有窗口中都有效，无需打开主界面。");
            chkHotkeys = Chk(c8, "启用全局快捷键", 16, 58, 300);
            Lbl(c8, "立即优化快捷键", 16, 94, 130, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            txtHotkeyOptimize = Txt(c8, 150, 90, 130, 28);
            Lbl(c8, "暂停 / 恢复快捷键", 300, 94, 140, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            txtHotkeyPause = Txt(c8, 446, 90, 130, 28);
            Lbl(c8, "示例：Ctrl+Alt+O；至少包含 Ctrl / Alt / Shift / Win 中的一个", 16, 126, 632, 22, 8F, FontStyle.Regular, pal.TextSecondary);

            // 9. 夜间免打扰
            Panel c9 = Card(20, 1570, 664, 160);
            SectionTitle(c9, "夜间免打扰", "启用夜间免打扰（自动优化和气泡通知暂停，手动优化不受影响）");
            chkQuiet = Chk(c9, "启用夜间免打扰（自动优化和气泡通知暂停，手动优化不受影响）", 16, 58, 630);
            Lbl(c9, "开始时间", 16, 96, 70, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numQuietStartH = Num(c9, 92, 92, 64, 0, 23, 23);
            Lbl(c9, ":", 160, 96, 14, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numQuietStartM = Num(c9, 176, 92, 64, 0, 59, 0);
            Lbl(c9, "结束时间", 272, 96, 70, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numQuietEndH = Num(c9, 348, 92, 64, 0, 23, 7);
            Lbl(c9, ":", 416, 96, 14, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            numQuietEndM = Num(c9, 432, 92, 64, 0, 59, 0);
            Lbl(c9, "时间格式 HH:mm，例如 23:00 到 07:00，可以跨午夜。", 16, 128, 632, 22, 8F, FontStyle.Regular, pal.TextSecondary);

            // 10. 精细进程规则与前台保护
            Panel c10 = Card(20, 1744, 664, 224);
            SectionTitle(c10, "精细流程规则", "更细粒度进程策略（每行：进程名|模式|阈值MB）");
            Lbl(c10, "模式：exclude = 始终跳过；threshold = 单独阈值；always = 始终按阈值处理。阈值 MB 仅对非 exclude 模式生效。",
                16, 54, 632, 22, 8F, FontStyle.Regular, pal.TextSecondary);
            txtRules = Txt(c10, 16, 78, 632, 96);
            txtRules.Multiline = true;
            txtRules.ScrollBars = ScrollBars.Vertical;
            txtRules.Font = UIFont(8.5F, FontStyle.Regular);
            chkForeground = Chk(c10, "自动优化时跳过当前前台进程（手动优化不受影响）", 16, 184, 630);

            // 11. 自定义优化预设
            Panel c11 = Card(20, 1982, 664, 196);
            SectionTitle(c11, "自定义预设", "从当前设置读取，或直接在下方选择已保存预设。");
            Lbl(c11, "选择要应用的预设", 16, 60, 130, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            cmbCustomPresets = new ComboBox();
            cmbCustomPresets.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCustomPresets.Location = P(150, 56);
            cmbCustomPresets.Size = Sz(280, 28);
            cmbCustomPresets.BackColor = pal.FieldFill;
            cmbCustomPresets.ForeColor = pal.TextPrimary;
            cmbCustomPresets.Font = UIFont(9F, FontStyle.Regular);
            c11.Controls.Add(cmbCustomPresets);
            btnApplyCustom = Btn(c11, "应用预设", 446, 54, 96, 34, SoftButtonKind.Secondary);
            btnDeleteCustom = Btn(c11, "删除预设", 550, 54, 96, 34, SoftButtonKind.Secondary);
            btnApplyCustom.Click += delegate { ApplyCustomPresetAndSave(); };
            btnDeleteCustom.Click += delegate { DeleteCustomPreset(); };
            Lbl(c11, "预设名称", 16, 104, 100, 24, 9F, FontStyle.Regular, pal.TextSecondary);
            txtPresetName = Txt(c11, 120, 100, 260, 28);
            btnSaveCustom = Btn(c11, "保存预设", 390, 98, 110, 34, SoftButtonKind.Secondary);
            btnSaveCustom.Click += delegate { SaveCustomPreset(); };
            Lbl(c11, "预设名称不能为空，也不能包含 | ; = 字符。", 16, 146, 632, 22, 8F, FontStyle.Regular, pal.TextSecondary);

            // 固定底栏
            SoftButton btnApply = Btn(this, "应用", 24, 628, 120, 40, SoftButtonKind.Primary);
            btnApply.Click += delegate { ApplyAll(); };
            lblStatus = Lbl(this, "所有修改需点击“应用”后生效", 160, 632, 380, 34, 8.5F, FontStyle.Regular, pal.TextSecondary);
            SoftButton btnClose = Btn(this, "关闭", 584, 628, 112, 40, SoftButtonKind.Secondary);
            btnClose.Click += delegate { Close(); };

            RefreshControls();
            RefreshLanguage();
        }

        private static Point P(int x, int y) { return new Point(UiScale.S(x), UiScale.S(y)); }
        private static Size Sz(int w, int h) { return new Size(UiScale.S(w), UiScale.S(h)); }
        private static Font UIFont(float size, FontStyle style) { return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point); }

        private Panel Card(int x, int y, int w, int h)
        {
            Panel p = new Panel();
            p.Location = P(x, y + 4);
            p.Size = Sz(w, h);
            p.BackColor = pal.CardFill;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(pal.CardBorder, 1f))
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
            content.Controls.Add(p);
            return p;
        }

        private int MaxScroll
        {
            get { return Math.Max(0, content.Height - scroll.ClientSize.Height); }
        }

        // 直接用鼠标滚轮事件更新目标偏移，由 15ms 计时器逐帧逼近目标值，避免一次性重排造成卡顿。
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != 0x020A || IsDisposed || !Visible) return false;
            Point cursor = Cursor.Position;
            Rectangle viewport = scroll.RectangleToScreen(scroll.ClientRectangle);
            if (!viewport.Contains(cursor)) return false;
            Control hit = HitDeepest(this, cursor);
            for (Control c = hit; c != null; c = c.Parent)
            {
                // 多行文本框与展开的下拉列表保留原生滚轮行为，不做拦截。
                TextBox tb = c as TextBox;
                if (tb != null && tb.Multiline) return false;
                ComboBox cb = c as ComboBox;
                if (cb != null && cb.DroppedDown) return false;
            }
            int delta = unchecked((short)((long)m.WParam >> 16));
            if (delta == 0) return false;
            float step = Math.Max(24f, UiScale.S(92)) * (delta / 120f);
            float max = MaxScroll;
            if (max <= 0f) return false;
            scrollTarget = Math.Max(0f, Math.Min(max, scrollTarget - step));
            if (!scrollTimer.Enabled) scrollTimer.Start();
            return true;
        }

        private Control HitDeepest(Control root, Point screenPoint)
        {
            Control current = root;
            while (current != null)
            {
                Point local = current.PointToClient(screenPoint);
                Control child = current.GetChildAtPoint(local);
                if (child == null) return current;
                current = child;
            }
            return root;
        }

        private void OnScrollTick()
        {
            float diff = scrollTarget - scrollOffset;
            if (Math.Abs(diff) < 1.2f)
            {
                scrollOffset = scrollTarget;
                scrollTimer.Stop();
            }
            else
            {
                scrollOffset += diff * 0.34f;
            }
            int top = -(int)Math.Round(scrollOffset);
            if (content.Top != top)
            {
                content.Top = top;
            }
            scroll.Invalidate();
        }

        private void PaintScrollBar(object sender, PaintEventArgs e)
        {
            int max = MaxScroll;
            if (max <= 0 || content.Height <= 0) return;
            int w = Math.Max(3, UiScale.S(4));
            int trackTop = UiScale.S(6);
            int trackH = scroll.ClientSize.Height - UiScale.S(12);
            if (trackH <= 0) return;
            float thumbH = Math.Max(UiScale.S(28), trackH * (float)scroll.ClientSize.Height / content.Height);
            float y = trackTop + (trackH - thumbH) * (Math.Max(0f, Math.Min(max, scrollOffset)) / max);
            int x = scroll.ClientSize.Width - UiScale.S(7) - w;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(105, pal.TextSecondary)))
            {
                e.Graphics.FillRectangle(b, x, (int)Math.Round(y), w, (int)Math.Round(thumbH));
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { Application.RemoveMessageFilter(this); } catch { }
            try { if (scrollTimer != null) { scrollTimer.Stop(); scrollTimer.Dispose(); } } catch { }
            base.OnFormClosed(e);
        }

        private void SectionTitle(Panel card, string title, string desc)
        {
            Lbl(card, title, 16, 8, 430, 24, 10F, FontStyle.Bold, pal.TextPrimary);
            Lbl(card, desc, 16, 32, 636, 22, 8F, FontStyle.Regular, pal.TextSecondary);
        }

        private Label Lbl(Control parent, string text, int x, int y, int w, int h, float size, FontStyle style, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = P(x, y);
            l.Size = Sz(w, h);
            l.BackColor = Color.Transparent;
            l.ForeColor = color;
            l.Font = UIFont(size, style);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.AutoEllipsis = true;
            parent.Controls.Add(l);
            return l;
        }

        private SoftCheckBox Chk(Control parent, string text, int x, int y, int w)
        {
            SoftCheckBox c = new SoftCheckBox();
            c.Text = text;
            c.Palette = pal;
            c.Font = UIFont(9F, FontStyle.Regular);
            c.Location = P(x, y);
            c.Size = Sz(w, 24);
            c.BackColor = Color.Transparent;
            parent.Controls.Add(c);
            return c;
        }

        private SoftNumeric Num(Control parent, int x, int y, int w, int min, int max, int value)
        {
            SoftNumeric n = new SoftNumeric();
            n.Palette = pal;
            n.Location = P(x, y);
            n.Size = Sz(w, 30);
            n.Minimum = min;
            n.Maximum = max;
            n.Value = value;
            parent.Controls.Add(n);
            return n;
        }

        private TextBox Txt(Control parent, int x, int y, int w, int h)
        {
            TextBox t = new TextBox();
            t.Location = P(x, y);
            t.Size = Sz(w, h);
            t.BackColor = pal.FieldFill;
            t.ForeColor = pal.TextPrimary;
            t.BorderStyle = BorderStyle.FixedSingle;
            t.Font = UIFont(9F, FontStyle.Regular);
            parent.Controls.Add(t);
            return t;
        }

        private SoftButton Btn(Control parent, string text, int x, int y, int w, int h, SoftButtonKind kind)
        {
            SoftButton b = new SoftButton();
            b.Text = text;
            b.Kind = kind;
            b.Palette = pal;
            b.Font = UIFont(9F, FontStyle.Regular);
            b.Location = P(x, y);
            b.Size = Sz(w, h);
            b.BackColor = Color.Transparent;
            parent.Controls.Add(b);
            return b;
        }

        private void RefreshControls()
        {
            Settings s = ctx.Settings;
            txtExclusions.Text = s.Exclusions ?? "";
            chkGuardIdle.Checked = s.GuardIdleEnabled;
            numIdle.Value = s.GuardIdleSeconds;
            chkGuardFs.Checked = s.GuardFullscreenEnabled;
            chkPause.Checked = s.AutoPaused;
            chkLowEnabled.Checked = s.LowMemoryEnabled;
            numLowPct.Value = s.LowMemoryThresholdPercent;
            numLowSustain.Value = s.LowMemorySustainSeconds;
            numLowCooldown.Value = s.LowMemoryCooldownMinutes;
            chkDaily.Checked = s.ScheduleDailyEnabled;
            int hh = s.ScheduleDailyMinute / 60;
            int mm = s.ScheduleDailyMinute % 60;
            txtTime.Text = hh.ToString("00", CultureInfo.InvariantCulture) + ":" + mm.ToString("00", CultureInfo.InvariantCulture);
            chkLock.Checked = s.ScheduleOnLock;
            chkWake.Checked = s.ScheduleOnWake;
            cmbPolicy.SelectedIndex = (int)s.NotifyPolicy;
            if (cmbPolicy.SelectedIndex < 0 || cmbPolicy.SelectedIndex > 3) cmbPolicy.SelectedIndex = 2;
            numNotifyMB.Value = s.NotifyThresholdMB;
            chkHighContrast.Checked = s.FollowHighContrast;
            txtRepo.Text = s.UpdateRepoUrl ?? "";
            chkUpdateStartup.Checked = s.UpdateCheckOnStartup;
            txtHotkeyOptimize.Text = s.HotkeyOptimize ?? "";
            txtHotkeyPause.Text = s.HotkeyPause ?? "";
            chkHotkeys.Checked = s.HotkeysEnabled;
            chkQuiet.Checked = s.QuietHoursEnabled;
            numQuietStartH.Value = s.QuietStartMinute / 60;
            numQuietStartM.Value = s.QuietStartMinute % 60;
            numQuietEndH.Value = s.QuietEndMinute / 60;
            numQuietEndM.Value = s.QuietEndMinute % 60;
            txtRules.Text = RulesToMultiline(s.ProcessRules);
            chkForeground.Checked = s.ForegroundProtectionEnabled;

            bool customActive = !string.IsNullOrEmpty(s.ActiveCustomPreset);
            lblPreset.Text = Loc.T("当前预设：") + (customActive ? s.ActiveCustomPreset : Settings.PresetLabel(s.Preset));
            for (int i = 0; i < 4; i++)
            {
                presetButtons[i].Kind = (!customActive && (int)s.Preset == i) ? SoftButtonKind.Primary : SoftButtonKind.Secondary;
            }
            // 自定义预设下拉：保持当前选择，没有选中项时默认第一条。
            string selectedName = cmbCustomPresets.SelectedItem as string;
            cmbCustomPresets.BeginUpdate();
            cmbCustomPresets.Items.Clear();
            List<CustomPreset> customs = PresetStore.ParseCustom(s.CustomPresets);
            for (int i = 0; i < customs.Count; i++) cmbCustomPresets.Items.Add(customs[i].Name);
            if (customs.Count > 0)
            {
                int idx = -1;
                if (!string.IsNullOrEmpty(selectedName)) idx = cmbCustomPresets.Items.IndexOf(selectedName);
                if (idx < 0 && customActive) idx = cmbCustomPresets.Items.IndexOf(s.ActiveCustomPreset);
                if (idx < 0) idx = 0;
                cmbCustomPresets.SelectedIndex = idx;
            }
            cmbCustomPresets.EndUpdate();
        }

        private static string RulesToMultiline(string data)
        {
            if (string.IsNullOrEmpty(data)) return "";
            List<string> lines = new List<string>();
            foreach (string raw in data.Split(new char[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim();
                if (line.Length > 0) lines.Add(line);
            }
            return string.Join(Environment.NewLine, lines.ToArray());
        }

        // 多语言切换后刷新本窗口：重译静态文案、组合框与预设状态；不丢弃尚未应用的编辑内容。
        public void RefreshLanguage()
        {
            if (IsDisposed) return;
            Loc.Apply(this);
            Text = Loc.T("MemOpt · 高级与维护");
            int policyIndex = cmbPolicy.SelectedIndex;
            cmbPolicy.BeginUpdate();
            cmbPolicy.Items.Clear();
            cmbPolicy.Items.AddRange(new object[]
            {
                Loc.T("关闭通知"), Loc.T("仅错误"), Loc.T("重要结果（推荐）"), Loc.T("全部结果")
            });
            cmbPolicy.SelectedIndex = Math.Max(0, Math.Min(3, policyIndex));
            cmbPolicy.EndUpdate();
            string selectedName = cmbCustomPresets.SelectedItem as string;
            cmbCustomPresets.BeginUpdate();
            cmbCustomPresets.Items.Clear();
            List<CustomPreset> customs = PresetStore.ParseCustom(ctx.Settings.CustomPresets);
            for (int i = 0; i < customs.Count; i++) cmbCustomPresets.Items.Add(customs[i].Name);
            if (cmbCustomPresets.Items.Count > 0)
            {
                int idx = string.IsNullOrEmpty(selectedName) ? 0 : cmbCustomPresets.Items.IndexOf(selectedName);
                cmbCustomPresets.SelectedIndex = idx >= 0 ? idx : 0;
            }
            cmbCustomPresets.EndUpdate();
            Settings st = ctx.Settings;
            bool customActive = !string.IsNullOrEmpty(st.ActiveCustomPreset);
            lblPreset.Text = Loc.T("当前预设：") + (customActive ? st.ActiveCustomPreset : Settings.PresetLabel(st.Preset));
            Invalidate(true);
        }

        private void SetStatus(string text)
        {
            lblStatus.Text = text;
        }

        // 重新读取调色板并刷新本窗口所有控件（用于系统高对比度切换与配置恢复）。
        public void RefreshSelfPalette()
        {
            pal = ThemePalette.ForSettings(ctx.Settings);
            BackColor = pal.BackgroundBottom;
            ForeColor = pal.TextPrimary;
            scroll.BackColor = pal.BackgroundBottom;
            content.BackColor = pal.BackgroundBottom;
            ApplyPalette(this);
            scroll.Invalidate();
            Invalidate(true);
        }

        private void ApplyPalette(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (ReferenceEquals(c, scroll) || ReferenceEquals(c, content))
                {
                    c.BackColor = pal.BackgroundBottom;
                }
                else if (c is Panel)
                {
                    c.BackColor = pal.CardFill;
                }
                else if (c is Label)
                {
                    c.ForeColor = pal.TextPrimary;
                    c.BackColor = Color.Transparent;
                }
                else if (c is TextBox || c is ComboBox)
                {
                    c.BackColor = pal.FieldFill;
                    c.ForeColor = pal.TextPrimary;
                }
                else if (c is SoftButton)
                {
                    ((SoftButton)c).Palette = pal;
                }
                else if (c is SoftCheckBox)
                {
                    ((SoftCheckBox)c).Palette = pal;
                }
                else if (c is SoftNumeric)
                {
                    ((SoftNumeric)c).Palette = pal;
                }
                ApplyPalette(c);
            }
        }

        private void RefreshMain()
        {
            if (ctx.MainForm != null && !ctx.MainForm.IsDisposed)
            {
                ctx.MainForm.ApplyViewSettings();
                ctx.MainForm.RefreshAutoCheckbox();
            }
        }

        private bool ApplyAll()
        {
            Settings s = ctx.Settings;
            bool oldFollowHighContrast = s.FollowHighContrast;
            UiTheme oldTheme = s.Theme;
            bool oldGlass = s.GlassEnabled;
            string newOpt = s.HotkeyOptimize;
            string newPause = s.HotkeyPause;
            if (chkHotkeys.Checked)
            {
                string hotErr;
                uint om, ok, pm, pk;
                if (!HotkeyManager.TryParse(txtHotkeyOptimize.Text, out om, out ok, out hotErr))
                {
                    MessageBox.Show(this, Loc.T(hotErr), Loc.T("快捷键无效"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtHotkeyOptimize.Focus();
                    return false;
                }
                if (!HotkeyManager.TryParse(txtHotkeyPause.Text, out pm, out pk, out hotErr))
                {
                    MessageBox.Show(this, Loc.T(hotErr), Loc.T("快捷键无效"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtHotkeyPause.Focus();
                    return false;
                }
                if (om == pm && ok == pk)
                {
                    MessageBox.Show(this, Loc.T("两个全局快捷键不能相同。"), Loc.T("快捷键无效"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtHotkeyPause.Focus();
                    return false;
                }
                newOpt = HotkeyManager.Format(om, ok);
                newPause = HotkeyManager.Format(pm, pk);
            }
            List<string> ruleErrors;
            List<ProcessRule> rules = PresetStore.ParseRules(txtRules.Text, out ruleErrors);
            if (ruleErrors.Count > 0)
            {
                MessageBox.Show(this, Loc.T("进程规则中有 ") + ruleErrors.Count + Loc.T(" 行无法解析：") + Environment.NewLine + ruleErrors[0],
                    Loc.T("进程规则格式错误"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtRules.Focus();
                return false;
            }
            DateTime t;
            string timeText = txtTime.Text.Trim();
            if (!DateTime.TryParseExact(timeText, new string[] { "H:mm", "HH:mm" }, CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out t))
            {
                MessageBox.Show(this, Loc.T("每日定时时间格式应为 HH:mm，例如 03:00。"), Loc.T("时间格式错误"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtTime.Focus();
                return false;
            }
            s.Exclusions = string.Join(";", MemoryOptimizer.ParseExclusions(txtExclusions.Text));
            s.HotkeysEnabled = chkHotkeys.Checked;
            if (chkHotkeys.Checked)
            {
                s.HotkeyOptimize = newOpt;
                s.HotkeyPause = newPause;
            }
            s.QuietHoursEnabled = chkQuiet.Checked;
            s.QuietStartMinute = numQuietStartH.Value * 60 + numQuietStartM.Value;
            s.QuietEndMinute = numQuietEndH.Value * 60 + numQuietEndM.Value;
            s.ForegroundProtectionEnabled = chkForeground.Checked;
            s.ProcessRules = PresetStore.FormatRules(rules);
            s.GuardIdleEnabled = chkGuardIdle.Checked;
            s.GuardIdleSeconds = numIdle.Value;
            s.GuardFullscreenEnabled = chkGuardFs.Checked;
            s.AutoPaused = chkPause.Checked;
            s.LowMemoryEnabled = chkLowEnabled.Checked;
            s.LowMemoryThresholdPercent = numLowPct.Value;
            s.LowMemorySustainSeconds = numLowSustain.Value;
            s.LowMemoryCooldownMinutes = numLowCooldown.Value;
            s.ScheduleDailyEnabled = chkDaily.Checked;
            s.ScheduleDailyMinute = t.Hour * 60 + t.Minute;
            s.ScheduleOnLock = chkLock.Checked;
            s.ScheduleOnWake = chkWake.Checked;
            s.NotifyPolicy = (NotificationPolicy)Math.Max(0, Math.Min(3, cmbPolicy.SelectedIndex));
            s.NotifyThresholdMB = numNotifyMB.Value;
            s.FollowHighContrast = chkHighContrast.Checked;
            s.UpdateRepoUrl = txtRepo.Text.Trim();
            s.UpdateCheckOnStartup = chkUpdateStartup.Checked;
            s.Save();
            // 快捷键注册可能因被其它程序占用而失败；失败时托盘上下文会回退快捷键字段，这里给出提示。
            string hkError = ctx.ApplyHotkeys();
            if (!string.IsNullOrEmpty(hkError))
            {
                RefreshControls();
                RefreshMain();
                SetStatus(Loc.T("快捷键设置失败：") + hkError);
                MessageBox.Show(this, Loc.T("快捷键设置失败：") + hkError, Loc.T("快捷键无效"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            // 应用后清理已规范化的文本框内容；外观相关开关变化时同时刷新本窗口与主窗口。
            if (oldFollowHighContrast != s.FollowHighContrast || oldTheme != s.Theme || oldGlass != s.GlassEnabled)
            {
                RefreshSelfPalette();
            }
            RefreshControls();
            RefreshMain();
            string hotkeyNotice = ctx.LastHotkeyNotice;
            SetStatus(!string.IsNullOrEmpty(hotkeyNotice) ? hotkeyNotice : (Loc.T("已保存并应用（") + DateTime.Now.ToString("HH:mm:ss") + Loc.T("）")));
            return true;
        }

        private void ApplyPresetAndSave(OptimizationPreset preset)
        {
            Settings s = ctx.Settings;
            s.ApplyPreset(preset);
            s.Save();
            RefreshControls();
            RefreshMain();
            SetStatus(Loc.Fmt("已应用“{0}”预设：阈值 {1}%、间隔 {2} 分钟、最小工作集 {3} MB。",
                Settings.PresetLabel(preset), s.ThresholdPercent, s.IntervalMinutes, s.MinProcessMB));
        }

        private void ApplyCustomPresetAndSave()
        {
            string name = cmbCustomPresets.SelectedItem as string;
            CustomPreset found = null;
            List<CustomPreset> list = PresetStore.ParseCustom(ctx.Settings.CustomPresets);
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Name, name, StringComparison.OrdinalIgnoreCase)) { found = list[i]; break; }
            }
            if (found == null)
            {
                SetStatus(Loc.T("未找到该自定义预设。"));
                return;
            }
            Settings s = ctx.Settings;
            s.ApplyCustomPreset(found);
            s.Save();
            RefreshControls();
            RefreshMain();
            SetStatus(Loc.Fmt("已应用“{0}”预设：阈值 {1}%、间隔 {2} 分钟、最小工作集 {3} MB。",
                found.Name, s.ThresholdPercent, s.IntervalMinutes, s.MinProcessMB));
        }

        private void SaveCustomPreset()
        {
            string name = txtPresetName.Text.Trim();
            if (name.Length == 0 || name.IndexOfAny(new char[] { '|', ';', '=' }) >= 0)
            {
                MessageBox.Show(this, Loc.T("预设名称不能为空，也不能包含 | ; = 字符。"), Loc.T("自定义预设"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPresetName.Focus();
                return;
            }
            if (name.Length > 40) name = name.Substring(0, 40);
            Settings s = ctx.Settings;
            List<CustomPreset> list = PresetStore.ParseCustom(s.CustomPresets);
            list.RemoveAll(delegate(CustomPreset p) { return string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase); });
            list.Add(s.ToCustomPreset(name));
            s.CustomPresets = PresetStore.FormatCustom(list);
            s.Save();
            txtPresetName.Text = "";
            RefreshControls();
            int idx = cmbCustomPresets.Items.IndexOf(name);
            if (idx >= 0) cmbCustomPresets.SelectedIndex = idx;
            SetStatus(Loc.T("预设已保存") + " · " + name);
        }

        private void DeleteCustomPreset()
        {
            string name = cmbCustomPresets.SelectedItem as string;
            if (string.IsNullOrEmpty(name)) return;
            if (MessageBox.Show(this, Loc.Fmt("确定删除预设“{0}”吗？", name), Loc.T("删除预设"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Settings s = ctx.Settings;
            List<CustomPreset> list = PresetStore.ParseCustom(s.CustomPresets);
            int before = list.Count;
            list.RemoveAll(delegate(CustomPreset p) { return string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase); });
            if (list.Count == before) return;
            s.CustomPresets = PresetStore.FormatCustom(list);
            if (string.Equals(s.ActiveCustomPreset, name, StringComparison.OrdinalIgnoreCase)) s.ActiveCustomPreset = "";
            s.Save();
            RefreshControls();
            RefreshMain();
            SetStatus(Loc.T("预设已删除") + " · " + name);
        }

        private void RunSelfTest()
        {
            List<DiagItem> items = Diagnostics.SelfTest(ctx.Settings);
            StringBuilder sb = new StringBuilder();
            int warnings = 0;
            for (int i = 0; i < items.Count; i++)
            {
                sb.AppendLine((items[i].Ok ? "[通过] " : "[警告] ") + items[i].Name + " - " + items[i].Detail);
                if (!items[i].Ok) warnings++;
            }
            txtLog.Text = sb.ToString();
            SetStatus(warnings == 0 ? "自检完成：全部通过" : "自检完成：有 " + warnings + " 项警告");
        }

        private void RepairConfig()
        {
            string msg = Diagnostics.Repair(ctx.Settings);
            RefreshControls();
            RefreshMain();
            txtLog.Text = msg + Environment.NewLine + "配置位置：" + Settings.FilePath;
            SetStatus("配置已修复并重新加载");
        }

        private void ExportDiag()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "导出诊断报告";
                dlg.Filter = "文本文件 (*.txt)|*.txt";
                dlg.FileName = "MemOpt-diagnostic-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".txt";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    File.WriteAllText(dlg.FileName, Diagnostics.BuildReport(ctx.Settings), new UTF8Encoding(false));
                    txtLog.Text = "诊断报告已导出：" + dlg.FileName;
                    SetStatus("诊断报告已导出");
                }
                catch (Exception ex)
                {
                    txtLog.Text = "导出失败：" + ex.Message;
                    SetStatus("导出失败");
                }
            }
        }

        private void BackupConfig()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = "备份 MemOpt 配置";
                dlg.Filter = "MemOpt 配置 (*.ini)|*.ini";
                dlg.FileName = "MemOptSetting-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".ini";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    ctx.Settings.Save();
                    File.Copy(Settings.FilePath, dlg.FileName, true);
                    txtLog.Text = "配置已备份到：" + dlg.FileName;
                    SetStatus("配置已备份");
                }
                catch (Exception ex)
                {
                    txtLog.Text = "备份失败：" + ex.Message;
                    SetStatus("备份失败");
                }
            }
        }

        private void RestoreConfig()
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择要恢复的 MemOpt 配置";
                dlg.Filter = "MemOpt 配置 (*.ini)|*.ini|所有文件 (*.*)|*.*";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string[] lines = File.ReadAllLines(dlg.FileName);
                    bool looksLikeIni = false;
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string l = lines[i].Trim();
                        if (l.Length == 0 || l.StartsWith("#") || l.StartsWith(";")) continue;
                        int idx = l.IndexOf('=');
                        if (idx > 0) { looksLikeIni = true; break; }
                    }
                    if (!looksLikeIni)
                    {
                        MessageBox.Show(this, "所选文件不是有效的配置文件（未找到 key=value 行）。", "恢复失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    File.Copy(dlg.FileName, Settings.FilePath, true);
                    ctx.ReloadSettings();
                    RefreshSelfPalette();
                    RefreshControls();
                    RefreshMain();
                    txtLog.Text = "已从备份恢复配置：" + dlg.FileName + Environment.NewLine + "部分外观更改将在下次打开窗口时完全生效。";
                    SetStatus("配置已恢复");
                }
                catch (Exception ex)
                {
                    txtLog.Text = "恢复失败：" + ex.Message;
                    SetStatus("恢复失败");
                }
            }
        }

        private void OpenDataDir()
        {
            try
            {
                Process.Start("explorer.exe", "\"" + Path.GetDirectoryName(Settings.FilePath) + "\"");
            }
            catch (Exception ex)
            {
                txtLog.Text = "无法打开数据目录：" + ex.Message;
            }
        }

        private void ApplyAdvice()
        {
            int threshold, interval, minMb;
            string msg = MemoryAdvisor.Recommend(ctx.Settings, out threshold, out interval, out minMb);
            if (MessageBox.Show(this, msg + "\n\n是否采用该推荐策略？仅修改阈值、间隔与最小工作集。", "智能推荐",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            string applied = MemoryAdvisor.ApplyRecommended(ctx.Settings);
            ctx.Settings.Save();
            RefreshControls();
            RefreshMain();
            lblPreset.Text = "当前预设：" + Settings.PresetLabel(ctx.Settings.Preset);
            txtLog.Text = "已采用推荐策略：" + applied;
            SetStatus("已采用推荐策略");
        }

        private void CheckUpdate()
        {
            ctx.Settings.UpdateRepoUrl = txtRepo.Text.Trim();
            ctx.Settings.Save();
            lblUpdate.Text = "正在检查…";
            Application.DoEvents();
            lblUpdate.Text = UpdateChecker.Check(ctx.Settings.UpdateRepoUrl);
            SetStatus("更新检查完成");
        }
    }
}
