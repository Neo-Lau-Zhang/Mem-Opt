using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MemOptLite
{
    internal static class LiteDraw
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = Math.Max(1f, radius * 2f);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    // 圆角扁平按钮，Lite 版只用于“立即优化 / 隐藏到托盘 / 退出程序”。
    internal sealed class LiteButton : Button
    {
        private bool hover;

        public Color FillColor = Color.FromArgb(79, 112, 214);
        public Color HoverColor = Color.FromArgb(66, 95, 196);
        public Color PressedColor = Color.FromArgb(55, 82, 178);
        public int Radius = 9;

        public LiteButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            BackColor = Color.Transparent;
            ForeColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
            Cursor = Cursors.Hand;
            UseVisualStyleBackColor = false;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = !Enabled ? Color.FromArgb(165, 177, 201) : (MouseButtons == MouseButtons.Left && hover ? PressedColor : (hover ? HoverColor : FillColor));
            using (GraphicsPath path = LiteDraw.RoundRect(r, Radius))
            using (SolidBrush b = new SolidBrush(fill))
                g.FillPath(b, path);
            TextRenderer.DrawText(g, Text, Font, Rectangle.Round(r), Enabled ? ForeColor : Color.FromArgb(240, 244, 250),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    // 四段柔和渐变的圆角内存进度条，只绘制已使用部分；未使用的轨道为纯色。
    internal sealed class LiteMemoryBar : Control
    {
        public double Percent;

        public LiteMemoryBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = Math.Max(1, Width - 1);
            float h = Math.Max(1, Height - 1);
            RectangleF track = new RectangleF(0, 0, w, h);
            using (GraphicsPath tp = LiteDraw.RoundRect(track, h / 2f))
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(225, 233, 246)))
                g.FillPath(tb, tp);
            float ratio = (float)Math.Max(0, Math.Min(100, Percent)) / 100f;
            if (ratio <= 0.005f) return;
            float fw = Math.Max(h, w * ratio);
            if (fw > w) fw = w;
            RectangleF filled = new RectangleF(0, 0, fw, h);
            using (GraphicsPath fp = LiteDraw.RoundRect(filled, h / 2f))
            using (LinearGradientBrush br = new LinearGradientBrush(new RectangleF(0, 0, w, h),
                Color.FromArgb(159, 195, 234), Color.FromArgb(232, 185, 188), 0f))
            {
                ColorBlend cb = new ColorBlend();
                cb.Colors = new Color[]
                {
                    Color.FromArgb(159, 195, 234),
                    Color.FromArgb(169, 214, 190),
                    Color.FromArgb(204, 222, 180),
                    Color.FromArgb(239, 217, 169),
                    Color.FromArgb(232, 185, 188)
                };
                cb.Positions = new float[] { 0f, 0.27f, 0.44f, 0.67f, 1f };
                br.InterpolationColors = cb;
                g.FillPath(br, fp);
            }
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TrayAppContext ctx;
        private readonly float scale;
        private readonly Color textColor = Color.FromArgb(29, 43, 69);
        private readonly Color mutedColor = Color.FromArgb(107, 123, 149);

        private readonly Label lblPercent;
        private readonly Label lblStatus;
        private readonly Label lblMemoryInfo;
        private readonly Label lblLast;
        private readonly LiteMemoryBar memBar;
        private readonly LiteButton btnOptimize;
        private readonly LiteButton btnHide;
        private readonly LiteButton btnExit;
        private readonly LiteButton btnSponsor;
        private readonly LiteButton btnThanks;
        private readonly CheckBox chkAuto;
        private readonly NumericUpDown numThreshold;
        private readonly NumericUpDown numInterval;
        private readonly CheckBox chkStartup;
        private bool loading;

        public MainForm(TrayAppContext context)
        {
            ctx = context;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = "MemOpt Lite · 内存优化";
            ClientSize = Sz(460, 562);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(238, 243, 251);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            try { Icon = AppIcon.Get(); } catch { }

            Label lblTitle = MakeLabel("MemOpt Lite", 24, 16, 260, 34, 16F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            Label lblSub = MakeLabel("极简内存优化 · 只保留核心功能", 26, 48, 340, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblSub.ForeColor = mutedColor;

            Label lblCaption = MakeLabel("内存占用", 44, 90, 160, 20, 9.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblPercent = MakeLabel("--.-%", 42, 108, 250, 48, 25F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblStatus = MakeLabel("读取中", 316, 92, 100, 22, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            lblStatus.ForeColor = Color.FromArgb(63, 127, 108);
            lblMemoryInfo = MakeLabel("正在读取系统内存…", 44, 158, 372, 18, 8F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblMemoryInfo.ForeColor = mutedColor;

            memBar = new LiteMemoryBar();
            memBar.Location = P(44, 184);
            memBar.Size = Sz(372, 14);
            memBar.Percent = 0;

            Label lblTick0 = MakeLabel("0", 44, 200, 30, 14, 7.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            Label lblTick50 = MakeLabel("50", 230, 200, 30, 14, 7.5F, FontStyle.Regular, ContentAlignment.MiddleCenter);
            Label lblTick100 = MakeLabel("100%", 386, 200, 30, 14, 7.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            lblTick0.ForeColor = mutedColor; lblTick50.ForeColor = mutedColor; lblTick100.ForeColor = mutedColor;

            btnOptimize = new LiteButton();
            btnOptimize.Text = "立即优化";
            btnOptimize.Location = P(44, 236);
            btnOptimize.Size = Sz(140, 38);
            btnOptimize.BackColor = Color.FromArgb(250, 252, 255);
            btnOptimize.Click += delegate { ctx.OptimizeNow(true); };

            lblLast = MakeLabel("上次优化：暂无记录", 198, 236, 236, 38, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblLast.ForeColor = mutedColor;

            Label lblAutoTitle = MakeLabel("自动优化", 44, 316, 180, 22, 10F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            chkAuto = MakeCheck("内存占用高于阈值时自动优化", 44, 344, 372, 22);
            chkAuto.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.SetAutoOptimize(chkAuto.Checked);
            };

            Label lblTh = MakeLabel("阈值", 44, 382, 42, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numThreshold = MakeNumeric(92, 376, 62, 50, 99, 1);
            numThreshold.ValueChanged += delegate { if (!loading) ctx.SetThreshold((int)numThreshold.Value); };
            Label lblTh2 = MakeLabel("% 时触发", 158, 382, 66, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            Label lblInt = MakeLabel("最短间隔", 238, 382, 62, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numInterval = MakeNumeric(304, 376, 58, 1, 240, 1);
            numInterval.ValueChanged += delegate { if (!loading) ctx.SetInterval((int)numInterval.Value); };
            Label lblMin = MakeLabel("分钟", 366, 382, 42, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            chkStartup = MakeCheck("开机自动启动（管理员权限，后台静默运行）", 44, 457, 372, 24);
            chkStartup.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.SetStartup(chkStartup.Checked);
            };

            btnHide = new LiteButton();
            btnHide.Text = "隐藏到托盘";
            btnHide.Location = P(24, 512);
            btnHide.Size = Sz(96, 34);
            btnHide.BackColor = Color.FromArgb(246, 241, 251);
            btnHide.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnHide.FillColor = Color.FromArgb(233, 239, 250);
            btnHide.HoverColor = Color.FromArgb(221, 231, 247);
            btnHide.PressedColor = Color.FromArgb(208, 221, 243);
            btnHide.ForeColor = textColor;
            btnHide.Click += delegate { Hide(); ctx.NotifyHiddenToTray(); };

            btnExit = new LiteButton();
            btnExit.Text = "退出程序";
            btnExit.Location = P(128, 512);
            btnExit.Size = Sz(84, 34);
            btnExit.BackColor = Color.FromArgb(246, 241, 251);
            btnExit.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnExit.FillColor = Color.FromArgb(233, 239, 250);
            btnExit.HoverColor = Color.FromArgb(221, 231, 247);
            btnExit.PressedColor = Color.FromArgb(208, 221, 243);
            btnExit.ForeColor = textColor;
            btnExit.Click += delegate { ctx.ExitApp(); };

            btnSponsor = new LiteButton();
            btnSponsor.Text = "赞助me!";
            btnSponsor.Location = P(220, 512);
            btnSponsor.Size = Sz(84, 34);
            btnSponsor.BackColor = Color.FromArgb(246, 241, 251);
            btnSponsor.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnSponsor.FillColor = Color.FromArgb(233, 239, 250);
            btnSponsor.HoverColor = Color.FromArgb(221, 231, 247);
            btnSponsor.PressedColor = Color.FromArgb(208, 221, 243);
            btnSponsor.ForeColor = textColor;
            btnSponsor.Click += delegate { OpenSponsorPage(); };

            btnThanks = new LiteButton();
            btnThanks.Text = "鸣谢榜单";
            btnThanks.Location = P(312, 512);
            btnThanks.Size = Sz(100, 34);
            btnThanks.BackColor = Color.FromArgb(246, 241, 251);
            btnThanks.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnThanks.FillColor = Color.FromArgb(233, 239, 250);
            btnThanks.HoverColor = Color.FromArgb(221, 231, 247);
            btnThanks.PressedColor = Color.FromArgb(208, 221, 243);
            btnThanks.ForeColor = textColor;
            btnThanks.Click += delegate
            {
                using (LiteThanksForm dlg = new LiteThanksForm(this))
                {
                    dlg.ShowDialog(this);
                }
            };

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSub, lblCaption, lblPercent, lblStatus, lblMemoryInfo, memBar,
                lblTick0, lblTick50, lblTick100, btnOptimize, lblLast,
                lblAutoTitle, chkAuto, lblTh, numThreshold, lblTh2, lblInt, numInterval, lblMin,
                chkStartup, btnHide, btnExit, btnSponsor, btnThanks
            });

            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (!ctx.Exiting)
                {
                    e.Cancel = true;
                    Hide();
                    ctx.NotifyHiddenToTray();
                }
            };

            RefreshFromSettings();
            try { UpdateStats(MemoryOptimizer.GetStatus()); } catch { }
        }

        public void RefreshFromSettings()
        {
            loading = true;
            try
            {
                chkAuto.Checked = ctx.Settings.AutoOptimize;
                numThreshold.Value = Math.Max(numThreshold.Minimum, Math.Min(numThreshold.Maximum, ctx.Settings.ThresholdPercent));
                numInterval.Value = Math.Max(numInterval.Minimum, Math.Min(numInterval.Maximum, ctx.Settings.IntervalMinutes));
                bool startup = false;
                try { startup = StartupManager.IsEnabled(); } catch { }
                chkStartup.Checked = startup;
            }
            finally { loading = false; }
        }

        public void SetBusy(bool busy)
        {
            btnOptimize.Enabled = !busy;
            btnOptimize.Text = busy ? "正在优化…" : "立即优化";
            btnOptimize.Invalidate();
        }

        public void UpdateStats(MemStatus st)
        {
            if (st == null) return;
            lblPercent.Text = st.UsedPercent.ToString("0.0") + "%";
            long total = (long)st.TotalBytes;
            long avail = (long)st.AvailBytes;
            long used = Math.Max(0, total - avail);
            lblMemoryInfo.Text = "已用 " + MemoryOptimizer.FormatSize(used) + "   ·   可用 " +
                MemoryOptimizer.FormatSize(avail) + "   ·   共 " + MemoryOptimizer.FormatSize(total);
            memBar.Percent = st.UsedPercent;
            memBar.Invalidate();
            if (st.UsedPercent >= ctx.Settings.ThresholdPercent)
            {
                lblStatus.Text = "建议优化";
                lblStatus.ForeColor = Color.FromArgb(178, 84, 78);
            }
            else if (st.UsedPercent >= ctx.Settings.ThresholdPercent - 15)
            {
                lblStatus.Text = "占用偏高";
                lblStatus.ForeColor = Color.FromArgb(165, 124, 52);
            }
            else
            {
                lblStatus.Text = "运行平稳";
                lblStatus.ForeColor = Color.FromArgb(63, 127, 108);
            }
        }

        public void UpdateResult(OptimizationResult r)
        {
            if (r == null) return;
            string head = "上次优化 " + r.Time.ToString("HH:mm") + " · ";
            if (!string.IsNullOrEmpty(r.Error))
            {
                lblLast.Text = head + "部分失败：" + r.Error;
            }
            else
            {
                lblLast.Text = head + "释放 " + MemoryOptimizer.FormatSize(r.FreedBytes) + "\r\n处理 " + r.ProcessCount + " 个进程";
            }
        }

        private static void OpenSponsorPage()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = SponsorDirectory.SponsorPage;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(236, 243, 252), Color.FromArgb(247, 241, 251), 90f))
                g.FillRectangle(bg, ClientRectangle);
            DrawCard(g, R(24, 76, 412, 218));
            DrawCard(g, R(24, 308, 412, 116));
            DrawCard(g, R(24, 438, 412, 60));
            base.OnPaint(e);
        }

        private void DrawCard(Graphics g, Rectangle r)
        {
            RectangleF shadow = new RectangleF(r.X, r.Y + S(2), r.Width, r.Height);
            using (GraphicsPath sp = LiteDraw.RoundRect(shadow, S(14)))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(18, 60, 92, 150)))
                g.FillPath(sb, sp);
            using (GraphicsPath p = LiteDraw.RoundRect(r, S(14)))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 252, 255)))
                g.FillPath(b, p);
            using (GraphicsPath p = LiteDraw.RoundRect(r, S(14)))
            using (Pen pen = new Pen(Color.FromArgb(219, 229, 244), Math.Max(1f, scale)))
                g.DrawPath(pen, p);
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, ContentAlignment align)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Location = P(x, y);
            l.Size = Sz(w, h);
            l.BackColor = Color.Transparent;
            l.ForeColor = textColor;
            l.Font = new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
            l.TextAlign = align;
            l.UseMnemonic = false;
            return l;
        }

        private CheckBox MakeCheck(string text, int x, int y, int w, int h)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.AutoSize = false;
            c.Location = P(x, y);
            c.Size = Sz(w, h);
            c.BackColor = Color.Transparent;
            c.ForeColor = textColor;
            c.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            c.UseVisualStyleBackColor = false;
            return c;
        }

        private NumericUpDown MakeNumeric(int x, int y, int w, int min, int max, int step)
        {
            NumericUpDown n = new NumericUpDown();
            n.Location = P(x, y);
            n.Size = Sz(w, 26);
            n.Minimum = min;
            n.Maximum = max;
            n.Increment = step;
            n.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            n.BackColor = Color.FromArgb(247, 249, 253);
            n.ForeColor = textColor;
            n.BorderStyle = BorderStyle.FixedSingle;
            return n;
        }

        private int S(int v) { return (int)Math.Round(v * scale); }
        private Point P(int x, int y) { return new Point(S(x), S(y)); }
        private Size Sz(int w, int h) { return new Size(S(w), S(h)); }
        private Rectangle R(int x, int y, int w, int h) { return new Rectangle(P(x, y), Sz(w, h)); }
    }
}
