using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using MemOpt.Shared;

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
        public double DisplayOffsetPercent;
        public Color TrackColor = Color.FromArgb(225, 233, 246);
        public Color[] BarColors = new Color[]
        {
            Color.FromArgb(159, 195, 234),
            Color.FromArgb(169, 214, 190),
            Color.FromArgb(204, 222, 180),
            Color.FromArgb(239, 217, 169),
            Color.FromArgb(232, 185, 188)
        };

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
            using (SolidBrush tb = new SolidBrush(TrackColor))
                g.FillPath(tb, tp);
            float ratio = (float)Math.Max(0, Math.Min(100, Percent + DisplayOffsetPercent)) / 100f;
            if (ratio <= 0.005f) return;
            float fw = Math.Max(h, w * ratio);
            if (fw > w) fw = w;
            RectangleF filled = new RectangleF(0, 0, fw, h);
            using (GraphicsPath fp = LiteDraw.RoundRect(filled, h / 2f))
            using (LinearGradientBrush br = new LinearGradientBrush(new RectangleF(0, 0, w, h),
                Color.FromArgb(159, 195, 234), Color.FromArgb(232, 185, 188), 0f))
            {
                ColorBlend cb = new ColorBlend();
                cb.Colors = (BarColors != null && BarColors.Length >= 5) ? BarColors : new Color[]
                {
                    Color.FromArgb(159, 195, 234), Color.FromArgb(169, 214, 190),
                    Color.FromArgb(204, 222, 180), Color.FromArgb(239, 217, 169), Color.FromArgb(232, 185, 188)
                };
                cb.Positions = new float[] { 0f, 0.27f, 0.44f, 0.67f, 1f };
                br.InterpolationColors = cb;
                g.FillPath(br, fp);
            }
        }
    }

    // 标题区节日入口：没有节日时显示“节日彩蛋…”，节日期间显示节日徽章样式。
    internal sealed class LiteFestivalChip : Control
    {
        public FestivalKind Kind = FestivalKind.None;
        public bool English;
        public Color Accent = Color.FromArgb(79, 112, 214);
        private bool hover;

        public LiteFestivalChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = Kind == FestivalKind.None
                ? (hover ? Color.FromArgb(232, 239, 252) : Color.FromArgb(246, 249, 255))
                : (hover ? Mix(Accent, Color.Black, 0.86f) : Accent);
            using (GraphicsPath p = LiteDraw.RoundRect(r, r.Height / 2f))
            using (SolidBrush b = new SolidBrush(fill))
                g.FillPath(b, p);
            if (Kind == FestivalKind.None)
            {
                using (GraphicsPath p = LiteDraw.RoundRect(r, r.Height / 2f))
                using (Pen pen = new Pen(Color.FromArgb(210, 222, 242), 1f))
                    g.DrawPath(pen, p);
            }
            string text = Kind == FestivalKind.None ? LiteLoc.T("main.festival") : FestivalText.Name(Kind, English);
            TextRenderer.DrawText(g, text, Font, Rectangle.Round(r), Kind == FestivalKind.None ? Color.FromArgb(59, 78, 118) : Color.White,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        private static Color Mix(Color a, Color b, float amountA)
        {
            float t = Math.Max(0f, Math.Min(1f, amountA));
            return Color.FromArgb((int)Math.Round(a.R * t + b.R * (1 - t)), (int)Math.Round(a.G * t + b.G * (1 - t)), (int)Math.Round(a.B * t + b.B * (1 - t)));
        }
    }

    internal sealed class MainForm : Form
    {
        private readonly TrayAppContext ctx;
        private readonly float scale;
        private readonly Color textColor = Color.FromArgb(29, 43, 69);
        private readonly Color mutedColor = Color.FromArgb(107, 123, 149);

        private readonly Label lblTitle;
        private readonly Label lblSub;
        private readonly Label lblCaption;
        private readonly Label lblPercent;
        private readonly Label lblStatus;
        private readonly Label lblMemoryInfo;
        private readonly Label lblTick0;
        private readonly Label lblTick50;
        private readonly Label lblTick100;
        private readonly Label lblAutoTitle;
        private readonly Label lblTh;
        private readonly Label lblTh2;
        private readonly Label lblInt;
        private readonly Label lblMin;
        private readonly Label lblLanguage;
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
        private readonly ComboBox cboLanguage;
        private readonly ToolTip tips;
        private readonly LiteFestivalChip festivalChip;
        private readonly FestivalAnimator festivalAnimator = new FestivalAnimator();
        private readonly Timer festivalTimer;
        private readonly Font titleNormalFont;
        private readonly Font titleBannerFont;
        private readonly Font subNormalFont;
        private readonly Font subBannerFont;
        private FestivalOptions festivalOptions;
        private FestivalKind festivalKind = FestivalKind.None;
        private double currentPercent;
        private Color bgTop = Color.FromArgb(236, 243, 252);
        private Color bgBottom = Color.FromArgb(247, 241, 251);
        private Color cardFill = Color.FromArgb(250, 252, 255);
        private Color cardBorder = Color.FromArgb(219, 229, 244);
        private Color accentColor = Color.FromArgb(79, 112, 214);
        private Color accentText = Color.White;
        private Color[] barColors = new Color[]
        {
            Color.FromArgb(159, 195, 234), Color.FromArgb(169, 214, 190),
            Color.FromArgb(204, 222, 180), Color.FromArgb(239, 217, 169), Color.FromArgb(232, 185, 188)
        };
        // 三张卡片由 OnPaint 按当前语言布局重绘，切换语言时同步更新。
        private Rectangle cardUsage;
        private Rectangle cardAuto;
        private Rectangle cardStartup;
        private MemStatus lastStats;
        private OptimizationResult lastResult;
        private bool busy;
        private bool loading;

        public MainForm(TrayAppContext context)
        {
            ctx = context;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
            Text = "";
            ClientSize = Sz(460, 562);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(238, 243, 251);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            try { Icon = AppIcon.Get(); } catch { }

            titleNormalFont = new Font("Microsoft YaHei UI", 16F, FontStyle.Bold, GraphicsUnit.Point);
            titleBannerFont = new Font("Microsoft YaHei UI", 13.5F, FontStyle.Bold, GraphicsUnit.Point);
            subNormalFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            subBannerFont = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
            lblTitle = MakeLabel("MemOpt Lite", 24, 16, 260, 34, 16F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblTitle.Font = titleNormalFont;
            lblSub = MakeLabel("", 26, 48, 340, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblSub.Font = subNormalFont;
            lblSub.ForeColor = mutedColor;

            // 语言选择器：放在标题区右上角，中文沿用紧凑位置，英文布局靠右对齐。
            lblLanguage = MakeLabel("", 286, 22, 50, 24, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            lblLanguage.ForeColor = mutedColor;
            cboLanguage = new ComboBox();
            cboLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            cboLanguage.FlatStyle = FlatStyle.Standard;
            cboLanguage.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            cboLanguage.BackColor = Color.FromArgb(250, 252, 255);
            cboLanguage.ForeColor = textColor;
            cboLanguage.Location = P(342, 22);
            cboLanguage.Size = Sz(94, 24);
            cboLanguage.Items.AddRange(LiteLoc.DisplayNames);
            cboLanguage.SelectedIndex = 0;
            cboLanguage.SelectedIndexChanged += delegate
            {
                if (loading) return;
                ctx.SetLanguage(LiteLoc.CodeAt(cboLanguage.SelectedIndex));
            };

            lblCaption = MakeLabel("", 44, 90, 160, 20, 9.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblPercent = MakeLabel("--.-%", 42, 108, 250, 48, 25F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblStatus = MakeLabel("", 316, 92, 100, 22, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            lblStatus.ForeColor = Color.FromArgb(63, 127, 108);
            lblMemoryInfo = MakeLabel("", 44, 158, 372, 18, 8F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblMemoryInfo.ForeColor = mutedColor;

            memBar = new LiteMemoryBar();
            memBar.Location = P(44, 184);
            memBar.Size = Sz(372, 14);
            memBar.Percent = 0;

            lblTick0 = MakeLabel("0", 44, 200, 30, 14, 7.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblTick50 = MakeLabel("50", 230, 200, 30, 14, 7.5F, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblTick100 = MakeLabel("100%", 386, 200, 30, 14, 7.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            lblTick0.ForeColor = mutedColor; lblTick50.ForeColor = mutedColor; lblTick100.ForeColor = mutedColor;

            btnOptimize = new LiteButton();
            btnOptimize.Location = P(44, 236);
            btnOptimize.Size = Sz(140, 38);
            btnOptimize.BackColor = Color.FromArgb(250, 252, 255);
            btnOptimize.Click += delegate { ctx.OptimizeNow(true); };

            lblLast = MakeLabel("", 198, 236, 236, 38, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblLast.ForeColor = mutedColor;
            lblLast.AutoEllipsis = true;

            lblAutoTitle = MakeLabel("", 44, 316, 180, 22, 10F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            chkAuto = MakeCheck("", 44, 344, 372, 22);
            chkAuto.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.SetAutoOptimize(chkAuto.Checked);
            };

            lblTh = MakeLabel("", 44, 382, 42, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numThreshold = MakeNumeric(92, 376, 62, 50, 99, 1);
            numThreshold.ValueChanged += delegate { if (!loading) ctx.SetThreshold((int)numThreshold.Value); };
            lblTh2 = MakeLabel("", 158, 382, 66, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblInt = MakeLabel("", 238, 382, 62, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numInterval = MakeNumeric(304, 376, 58, 1, 240, 1);
            numInterval.ValueChanged += delegate { if (!loading) ctx.SetInterval((int)numInterval.Value); };
            lblMin = MakeLabel("", 366, 382, 42, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            chkStartup = MakeCheck("", 44, 457, 372, 24);
            chkStartup.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.SetStartup(chkStartup.Checked);
            };

            btnHide = new LiteButton();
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

            festivalChip = new LiteFestivalChip();
            festivalChip.Text = "";
            festivalChip.Click += delegate { ctx.OpenFestivalSettings(); };
            festivalTimer = new Timer();
            festivalTimer.Interval = 50;
            festivalTimer.Tick += delegate { OnFestivalTick(); };

            tips = new ToolTip();
            tips.AutoPopDelay = 8000;
            tips.InitialDelay = 350;
            tips.ReshowDelay = 100;
            tips.ShowAlways = true;

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSub, lblLanguage, cboLanguage, lblCaption, lblPercent, lblStatus, lblMemoryInfo, memBar,
                lblTick0, lblTick50, lblTick100, btnOptimize, lblLast,
                lblAutoTitle, chkAuto, lblTh, numThreshold, lblTh2, lblInt, numInterval, lblMin,
                chkStartup, btnHide, btnExit, btnSponsor, btnThanks, festivalChip
            });
            festivalChip.BringToFront();
            Control[] passive = new Control[]
            {
                lblTitle, lblSub, lblLanguage, lblCaption, lblPercent, lblStatus, lblMemoryInfo,
                lblTick0, lblTick50, lblTick100, lblLast, lblAutoTitle, lblTh, lblTh2, lblInt, lblMin
            };
            for (int i = 0; i < passive.Length; i++)
                passive[i].Click += delegate { HandleFestivalClick(PointToClient(Control.MousePosition)); };

            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (!ctx.Exiting)
                {
                    e.Cancel = true;
                    Hide();
                    ctx.NotifyHiddenToTray();
                }
            };
            FormClosed += delegate { LiteLoc.LanguageChanged -= OnLanguageChanged; };
            LiteLoc.LanguageChanged += OnLanguageChanged;

            ApplyLanguage();
            RefreshFromSettings();
            try { UpdateStats(MemoryOptimizer.GetStatus()); } catch { }
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (!IsDisposed) ApplyLanguage();
        }

        // 按当前语言刷新全部文案、提示气泡与控件坐标。
        // 中文沿用原来的 460 宽紧凑布局；英文内容更长，改用 580 宽的加宽布局，
        // 三张卡片、标签、输入框、按钮与进度条一起重新排布。
        public void ApplyLanguage()
        {
            bool en = LiteLoc.IsEnglish;
            loading = true;
            try
            {
                int index = LiteLoc.IndexOf(LiteLoc.Current);
                if (cboLanguage.SelectedIndex != index) cboLanguage.SelectedIndex = index;
            }
            finally { loading = false; }

            SuspendLayout();

            // 与语言相关的静态文案
            Text = LiteLoc.T("app.title");
            lblSub.Text = LiteLoc.T("main.subtitle");
            lblCaption.Text = LiteLoc.T("main.caption");
            lblStatus.Text = LiteLoc.T("main.status.reading");
            lblMemoryInfo.Text = LiteLoc.T("main.memInfo.loading");
            lblLast.Text = LiteLoc.T("main.last.none");
            lblAutoTitle.Text = LiteLoc.T("main.autoTitle");
            chkAuto.Text = LiteLoc.T("main.autoCheck");
            lblTh.Text = LiteLoc.T("main.threshold");
            lblTh2.Text = LiteLoc.T("main.triggerSuffix");
            lblInt.Text = LiteLoc.T("main.intervalLabel");
            lblMin.Text = LiteLoc.T("main.unitMinutes");
            chkStartup.Text = LiteLoc.T("main.startupCheck");
            btnHide.Text = LiteLoc.T("main.hide");
            btnExit.Text = LiteLoc.T("main.exit");
            btnSponsor.Text = LiteLoc.T("main.sponsor");
            btnThanks.Text = LiteLoc.T("main.thanks");
            lblLanguage.Text = LiteLoc.T("main.language");
            btnOptimize.Text = busy ? LiteLoc.T("main.optimizing") : LiteLoc.T("main.optimize");

            if (en)
            {
                // 英文加宽布局：客户区 580 × 562，卡片宽 520（左右各 30）。
                lblTitle.Bounds = R(24, 16, 260, 34);
                lblSub.Bounds = R(26, 48, 360, 18);
                lblLanguage.Bounds = R(386, 22, 68, 24);
                cboLanguage.Bounds = R(460, 22, 96, 24);
                lblCaption.Bounds = R(50, 90, 200, 20);
                lblPercent.Bounds = R(48, 108, 280, 48);
                lblStatus.Bounds = R(330, 92, 200, 22);
                lblMemoryInfo.Bounds = R(50, 158, 480, 18);
                memBar.Bounds = R(50, 184, 480, 14);
                // 英文刻度标签加高 4px、拉宽“100%”标签，避免原版紧凑标签在英文界面裁切文字。
                lblTick0.Bounds = R(50, 199, 30, 18);
                lblTick50.Bounds = R(275, 199, 30, 18);
                lblTick100.Bounds = R(490, 199, 40, 18);
                btnOptimize.Bounds = R(50, 236, 160, 38);
                lblLast.Bounds = R(220, 236, 310, 38);
                lblAutoTitle.Bounds = R(50, 316, 240, 22);
                chkAuto.Bounds = R(50, 344, 480, 22);
                lblTh.Bounds = R(50, 382, 72, 20);
                numThreshold.Bounds = R(126, 376, 62, 26);
                lblTh2.Bounds = R(198, 382, 72, 20);
                lblInt.Bounds = R(292, 382, 100, 20);
                numInterval.Bounds = R(396, 376, 58, 26);
                lblMin.Bounds = R(460, 382, 44, 20);
                chkStartup.Bounds = R(50, 457, 480, 24);
                btnHide.Bounds = R(30, 512, 124, 34);
                btnExit.Bounds = R(176, 512, 84, 34);
                btnSponsor.Bounds = R(282, 512, 136, 34);
                btnThanks.Bounds = R(441, 512, 108, 34);
                cardUsage = R(30, 76, 520, 218);
                cardAuto = R(30, 308, 520, 116);
                cardStartup = R(30, 438, 520, 60);
                ClientSize = Sz(580, 562);
            }
            else
            {
                // 中文布局：与历史版本保持一致的尺寸和坐标。
                lblTitle.Bounds = R(24, 16, 260, 34);
                lblSub.Bounds = R(26, 48, 340, 18);
                lblLanguage.Bounds = R(286, 22, 50, 24);
                cboLanguage.Bounds = R(342, 22, 94, 24);
                lblCaption.Bounds = R(44, 90, 160, 20);
                lblPercent.Bounds = R(42, 108, 250, 48);
                lblStatus.Bounds = R(316, 92, 100, 22);
                lblMemoryInfo.Bounds = R(44, 158, 372, 18);
                memBar.Bounds = R(44, 184, 372, 14);
                lblTick0.Bounds = R(44, 200, 30, 14);
                lblTick50.Bounds = R(230, 200, 30, 14);
                lblTick100.Bounds = R(386, 200, 30, 14);
                btnOptimize.Bounds = R(44, 236, 140, 38);
                lblLast.Bounds = R(198, 236, 236, 38);
                lblAutoTitle.Bounds = R(44, 316, 180, 22);
                chkAuto.Bounds = R(44, 344, 372, 22);
                lblTh.Bounds = R(44, 382, 42, 20);
                numThreshold.Bounds = R(92, 376, 62, 26);
                lblTh2.Bounds = R(158, 382, 66, 20);
                lblInt.Bounds = R(238, 382, 62, 20);
                numInterval.Bounds = R(304, 376, 58, 26);
                lblMin.Bounds = R(366, 382, 42, 20);
                chkStartup.Bounds = R(44, 457, 372, 24);
                btnHide.Bounds = R(24, 512, 96, 34);
                btnExit.Bounds = R(128, 512, 84, 34);
                btnSponsor.Bounds = R(220, 512, 84, 34);
                btnThanks.Bounds = R(312, 512, 100, 34);
                cardUsage = R(24, 76, 412, 218);
                cardAuto = R(24, 308, 412, 116);
                cardStartup = R(24, 438, 412, 60);
                ClientSize = Sz(460, 562);
            }

            // 提示气泡随语言更新。
            tips.SetToolTip(cboLanguage, LiteLoc.T("tip.language"));
            tips.SetToolTip(lblLanguage, LiteLoc.T("tip.language"));
            tips.SetToolTip(numThreshold, LiteLoc.T("tip.threshold"));
            tips.SetToolTip(numInterval, LiteLoc.T("tip.interval"));
            tips.SetToolTip(btnSponsor, LiteLoc.T("tip.sponsor"));
            tips.SetToolTip(festivalChip, LiteLoc.T("tip.festival"));

            ResumeLayout(false);

            // 重新渲染会随语言变化的动态文本：状态、上次优化结果、完整提示。
            if (lastStats != null) UpdateStats(lastStats);
            if (lastResult != null) UpdateResult(lastResult);
            tips.SetToolTip(lblLast, lblLast.Text);
            ApplyFestivalSettings();
            KeepOnScreen();
            Invalidate(true);
        }

        private void LayoutFestivalChip()
        {
            if (festivalKind == FestivalKind.NationalDay)
            {
                // 顶部横幅占 26px，标题区在国庆日压缩字号与间距，避免文字被横幅遮住。
                lblTitle.Font = titleBannerFont;
                lblTitle.Bounds = R(24, 26, 260, 28);
                lblSub.Font = subBannerFont;
                lblSub.Bounds = R(26, 51, LiteLoc.IsEnglish ? 380 : 330, 16);
            }
            else
            {
                lblTitle.Font = titleNormalFont;
                lblTitle.Bounds = R(24, 16, 260, 34);
                lblSub.Font = subNormalFont;
                lblSub.Bounds = LiteLoc.IsEnglish ? R(26, 48, 360, 18) : R(26, 48, 340, 18);
            }
            if (LiteLoc.IsEnglish) festivalChip.Bounds = R(214, 18, 158, 26);
            else festivalChip.Bounds = R(180, 18, 98, 26);
            if (festivalKind == FestivalKind.MidAutumn)
                lblStatus.Bounds = LiteLoc.IsEnglish ? R(260, 92, 160, 22) : R(250, 92, 100, 22);
            else
                lblStatus.Bounds = LiteLoc.IsEnglish ? R(330, 92, 200, 22) : R(316, 92, 100, 22);
        }

        /// <summary>配置变化、跨天或语言切换时重新读取节日开关并刷新 Lite 外观。</summary>
        public void ApplyFestivalSettings()
        {
            if (IsDisposed || festivalTimer == null) return;
            festivalOptions = ctx.Settings.Festival ?? new FestivalOptions();
            festivalKind = FestivalCalendar.Active(FestivalCalendar.Now, festivalOptions);
            festivalAnimator.Configure(festivalKind, festivalOptions.ReduceMotion, true, false);
            ConfigureFestivalColors();
            memBar.DisplayOffsetPercent = 0;
            festivalChip.Kind = festivalKind;
            festivalChip.English = LiteLoc.IsEnglish;
            festivalChip.Accent = accentColor;
            LayoutFestivalChip();
            festivalChip.Invalidate();
            UpdateFestivalTimer();
            Invalidate(true);
        }

        private void ConfigureFestivalColors()
        {
            Color[] palette;
            switch (festivalKind)
            {
                case FestivalKind.SpringFestival:
                    bgTop = Color.FromArgb(255, 244, 239); bgBottom = Color.FromArgb(255, 232, 232);
                    cardFill = Color.FromArgb(255, 251, 246); cardBorder = Color.FromArgb(245, 215, 198);
                    accentColor = Color.FromArgb(198, 40, 40); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(232, 160, 150), Color.FromArgb(242, 188, 140), Color.FromArgb(250, 214, 150), Color.FromArgb(236, 178, 170), Color.FromArgb(224, 150, 150) };
                    break;
                case FestivalKind.Halloween:
                    bgTop = Color.FromArgb(250, 239, 225); bgBottom = Color.FromArgb(243, 231, 247);
                    cardFill = Color.FromArgb(255, 251, 243); cardBorder = Color.FromArgb(235, 213, 191);
                    accentColor = Color.FromArgb(196, 92, 22); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(210, 165, 225), Color.FromArgb(236, 170, 130), Color.FromArgb(250, 200, 120), Color.FromArgb(220, 160, 200), Color.FromArgb(170, 150, 220) };
                    break;
                case FestivalKind.Christmas:
                    bgTop = Color.FromArgb(236, 247, 242); bgBottom = Color.FromArgb(251, 235, 239);
                    cardFill = Color.FromArgb(252, 255, 252); cardBorder = Color.FromArgb(204, 228, 214);
                    accentColor = Color.FromArgb(46, 125, 50); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(160, 210, 180), Color.FromArgb(200, 120, 120), Color.FromArgb(240, 190, 140), Color.FromArgb(170, 200, 150), Color.FromArgb(210, 150, 150) };
                    break;
                case FestivalKind.AprilFools:
                    bgTop = Color.FromArgb(252, 238, 250); bgBottom = Color.FromArgb(234, 248, 246);
                    cardFill = Color.FromArgb(255, 252, 255); cardBorder = Color.FromArgb(233, 205, 233);
                    accentColor = Color.FromArgb(156, 39, 176); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(255, 150, 200), Color.FromArgb(255, 210, 120), Color.FromArgb(150, 220, 240), Color.FromArgb(190, 160, 250), Color.FromArgb(150, 230, 190) };
                    break;
                case FestivalKind.NationalDay:
                    bgTop = Color.FromArgb(255, 242, 234); bgBottom = Color.FromArgb(255, 229, 224);
                    cardFill = Color.FromArgb(255, 250, 244); cardBorder = Color.FromArgb(246, 210, 193);
                    accentColor = Color.FromArgb(198, 40, 40); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(240, 170, 150), Color.FromArgb(250, 200, 140), Color.FromArgb(240, 150, 130), Color.FromArgb(250, 220, 160), Color.FromArgb(230, 160, 150) };
                    break;
                case FestivalKind.MidAutumn:
                    bgTop = Color.FromArgb(238, 243, 252); bgBottom = Color.FromArgb(255, 246, 227);
                    cardFill = Color.FromArgb(255, 253, 246); cardBorder = Color.FromArgb(233, 222, 199);
                    accentColor = Color.FromArgb(155, 107, 32); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(170, 190, 235), Color.FromArgb(220, 205, 240), Color.FromArgb(255, 225, 160), Color.FromArgb(250, 200, 140), Color.FromArgb(210, 160, 120) };
                    break;
                default:
                    bgTop = Color.FromArgb(236, 243, 252); bgBottom = Color.FromArgb(247, 241, 251);
                    cardFill = Color.FromArgb(250, 252, 255); cardBorder = Color.FromArgb(219, 229, 244);
                    accentColor = Color.FromArgb(79, 112, 214); accentText = Color.White;
                    palette = new Color[] { Color.FromArgb(159, 195, 234), Color.FromArgb(169, 214, 190), Color.FromArgb(204, 222, 180), Color.FromArgb(239, 217, 169), Color.FromArgb(232, 185, 188) };
                    break;
            }
            barColors = palette;
            memBar.BarColors = palette;
            memBar.TrackColor = Mix(cardBorder, cardFill, 0.55f);

            Color neutralFill = Mix(accentColor, Color.White, 0.10f);
            Color neutralHover = Mix(accentColor, Color.White, 0.18f);
            Color neutralPressed = Mix(accentColor, Color.White, 0.28f);
            LiteButton[] neutral = new LiteButton[] { btnHide, btnExit, btnSponsor, btnThanks };
            for (int i = 0; i < neutral.Length; i++)
            {
                neutral[i].BackColor = bgBottom;
                neutral[i].FillColor = neutralFill;
                neutral[i].HoverColor = neutralHover;
                neutral[i].PressedColor = neutralPressed;
                neutral[i].ForeColor = textColor;
                neutral[i].Invalidate();
            }
            btnOptimize.BackColor = cardFill;
            btnOptimize.FillColor = accentColor;
            btnOptimize.HoverColor = Mix(accentColor, Color.Black, 0.88f);
            btnOptimize.PressedColor = Mix(accentColor, Color.Black, 0.78f);
            btnOptimize.ForeColor = accentText;
            btnOptimize.Invalidate();
            cboLanguage.BackColor = cardFill;
            cboLanguage.ForeColor = textColor;
            festivalChip.Accent = accentColor;
        }

        private static Color Mix(Color a, Color b, float amountA)
        {
            float t = Math.Max(0f, Math.Min(1f, amountA));
            return Color.FromArgb((int)Math.Round(a.R * t + b.R * (1 - t)),
                (int)Math.Round(a.G * t + b.G * (1 - t)), (int)Math.Round(a.B * t + b.B * (1 - t)));
        }

        private bool FestivalNeedsTimer()
        {
            if (festivalKind == FestivalKind.None || festivalOptions == null) return false;
            if (festivalKind == FestivalKind.AprilFools) return true;
            if (festivalOptions.ReduceMotion) return false;
            if (festivalKind == FestivalKind.Halloween || festivalKind == FestivalKind.NationalDay) return true;
            return festivalAnimator.ParticleCount > 0;
        }

        private void UpdateFestivalTimer()
        {
            if (festivalTimer == null) return;
            if (FestivalNeedsTimer())
            {
                if (!festivalTimer.Enabled) festivalTimer.Start();
            }
            else festivalTimer.Stop();
        }

        private void OnFestivalTick()
        {
            if (IsDisposed || festivalKind == FestivalKind.None || festivalOptions == null) return;
            festivalAnimator.Update(ClientRectangle);
            if (festivalKind == FestivalKind.AprilFools)
            {
                double shown = festivalAnimator.AprilDisplay(currentPercent, FestivalCalendar.Now);
                memBar.DisplayOffsetPercent = shown - currentPercent;
                memBar.Invalidate();
            }
            if (!FestivalNeedsTimer()) festivalTimer.Stop();
            Invalidate();
        }

        private Rectangle MoonRect()
        {
            int lw = LiteLoc.IsEnglish ? 580 : 460;
            return R(lw - 92, 78, 74, 74);
        }

        private void HandleFestivalClick(Point p)
        {
            if (festivalKind == FestivalKind.None || festivalOptions == null) return;
            if (festivalKind == FestivalKind.MidAutumn && MoonRect().Contains(p))
            {
                festivalAnimator.SpawnOsmanthus(p, ClientRectangle);
                FestivalCardForm.ShowCard(this, festivalKind, LiteLoc.IsEnglish);
                if (!festivalOptions.ReduceMotion) festivalTimer.Start();
                Invalidate();
                return;
            }
            if (festivalKind == FestivalKind.Christmas)
            {
                festivalAnimator.SpawnSnow(p, ClientRectangle);
                if (!festivalOptions.ReduceMotion) festivalTimer.Start();
                Invalidate();
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) HandleFestivalClick(e.Location);
        }

        // 运行时从中文切到英文窗口会变宽；若超出工作区则把窗口移回屏幕内。
        private void KeepOnScreen()
        {
            if (!Visible || WindowState != FormWindowState.Normal) return;
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int x = Left;
            int y = Top;
            if (Right > wa.Right) x = wa.Right - Width;
            if (x < wa.Left) x = wa.Left;
            if (Bottom > wa.Bottom) y = wa.Bottom - Height;
            if (y < wa.Top) y = wa.Top;
            if (x != Left || y != Top) Location = new Point(x, y);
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

        public void SetBusy(bool isBusy)
        {
            busy = isBusy;
            btnOptimize.Enabled = !busy;
            btnOptimize.Text = busy ? LiteLoc.T("main.optimizing") : LiteLoc.T("main.optimize");
            btnOptimize.Invalidate();
        }

        public void UpdateStats(MemStatus st)
        {
            if (st == null) return;
            lastStats = st;
            lblPercent.Text = st.UsedPercent.ToString("0.0") + "%";
            long total = (long)st.TotalBytes;
            long avail = (long)st.AvailBytes;
            long used = Math.Max(0, total - avail);
            lblMemoryInfo.Text = LiteLoc.F("main.memInfo", MemoryOptimizer.FormatSize(used),
                MemoryOptimizer.FormatSize(avail), MemoryOptimizer.FormatSize(total));
            currentPercent = st.UsedPercent;
            memBar.Percent = st.UsedPercent;
            memBar.Invalidate();
            if (st.UsedPercent >= ctx.Settings.ThresholdPercent)
            {
                lblStatus.Text = LiteLoc.T("main.status.optimize");
                lblStatus.ForeColor = Color.FromArgb(178, 84, 78);
            }
            else if (st.UsedPercent >= ctx.Settings.ThresholdPercent - 15)
            {
                lblStatus.Text = LiteLoc.T("main.status.high");
                lblStatus.ForeColor = Color.FromArgb(165, 124, 52);
            }
            else
            {
                lblStatus.Text = LiteLoc.T("main.status.ok");
                lblStatus.ForeColor = Color.FromArgb(63, 127, 108);
            }
        }

        public void UpdateResult(OptimizationResult r)
        {
            if (r == null) return;
            lastResult = r;
            string head = LiteLoc.F("main.last.head", r.Time.ToString("HH:mm"));
            if (!string.IsNullOrEmpty(r.Error))
            {
                lblLast.Text = head + LiteLoc.F("main.last.partial", r.Error);
            }
            else
            {
                lblLast.Text = head + LiteLoc.F("main.last.ok", MemoryOptimizer.FormatSize(r.FreedBytes), r.ProcessCount);
            }
            tips.SetToolTip(lblLast, lblLast.Text);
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
                bgTop, bgBottom, 90f))
                g.FillRectangle(bg, ClientRectangle);
            bool en = LiteLoc.IsEnglish;
            if (festivalKind != FestivalKind.None)
            {
                GraphicsState state = g.Save();
                g.ScaleTransform(scale, scale);
                festivalAnimator.PaintBackdrop(g, new Rectangle(0, 0, (int)Math.Round(ClientSize.Width / scale), (int)Math.Round(ClientSize.Height / scale)), en);
                g.Restore(state);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
            DrawCard(g, cardUsage);
            DrawCard(g, cardAuto);
            DrawCard(g, cardStartup);
            if (festivalKind == FestivalKind.MidAutumn)
            {
                GraphicsState ms = g.Save();
                g.ScaleTransform(scale, scale);
                festivalAnimator.PaintMoon(g, new Rectangle(0, 0,
                    (int)Math.Round(ClientSize.Width / scale), (int)Math.Round(ClientSize.Height / scale)));
                g.Restore(ms);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }
            if (festivalKind != FestivalKind.None)
                festivalAnimator.Paint(g, ClientRectangle, en, RectangleF.Empty, RectangleF.Empty);
            base.OnPaint(e);
        }

        private void DrawCard(Graphics g, Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return;
            RectangleF shadow = new RectangleF(r.X, r.Y + S(2), r.Width, r.Height);
            using (GraphicsPath sp = LiteDraw.RoundRect(shadow, S(14)))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(18, 60, 92, 150)))
                g.FillPath(sb, sp);
            using (GraphicsPath p = LiteDraw.RoundRect(r, S(14)))
            using (SolidBrush b = new SolidBrush(cardFill))
                g.FillPath(b, p);
            using (GraphicsPath p = LiteDraw.RoundRect(r, S(14)))
            using (Pen pen = new Pen(cardBorder, Math.Max(1f, scale)))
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
