// 主界面：圆角卡片式布局，实时内存进度条、一键优化与状态摘要。
// 所有位置与尺寸按照系统 DPI 等比缩放，避免高缩放比下位图拉伸造成文字发虚。
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using MemOpt.Shared;

namespace MemOpt
{
    internal sealed class MainForm : Form
    {
        private const string FontName = "Microsoft YaHei UI";

        private readonly TrayAppContext ctx;
        private ThemePalette pal = ThemePalette.Get(UiTheme.Light, false);
        private readonly MouseGlow glow;
        private readonly BlurBackdrop blurBackdrop;
        private Bitmap backdrop;
        private Size backdropSize;

        private SoftButton btnSettings;
        private SegmentedMemoryBar memBar;
        private SoftButton btnOptimize;
        private SoftButton btnHide;
        private SoftButton btnExit;
        private SoftButton btnOpen;
        private SoftButton btnHelp;
        private SoftButton btnHistory;
        private SoftButton btnAdvanced;
        private SoftButton btnThanks;

        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblMemCaption;
        private Label lblPercent;
        private Label lblMemHint;
        private Label[] tickLabels;
        private Label lblUsedCaption;
        private Label lblAvailCaption;
        private Label lblTotalCaption;
        private Label lblUsedValue;
        private Label lblAvailValue;
        private Label lblTotalValue;
        private Label lblLastTitle;
        private Label lblLast;
        private Label lblAutoSummary;
        private Label lblMode;
        private Label lblFooterHint;

        private bool hasStats;
        private double currentPercent;
        private bool busyState;
        private bool englishLayout;
        private OptimizationResult lastResult;
        private readonly Font chipFont = new Font(FontName, 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        private readonly FestivalAnimator festivalAnimator = new FestivalAnimator();
        private readonly Timer festivalTimer;
        private FestivalOptions festivalOptions;
        private FestivalKind festivalKind = FestivalKind.None;

        public MainForm(TrayAppContext context)
        {
            ctx = context;
            Text = "MemOpt · 内存优化";
            ClientSize = new Size(UiScale.S(480), UiScale.S(616));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            Icon = AppIcon.Get();
            Font = UiDefaults.BaseFont;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            BuildUi();
            glow = new MouseGlow(this);
            glow.Attach(this);
            blurBackdrop = new BlurBackdrop();
            festivalTimer = new Timer();
            festivalTimer.Interval = 33;
            festivalTimer.Tick += delegate { OnFestivalTick(); };
            ApplyViewSettings();
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, ContentAlignment align)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Bounds = UiScale.Rect(x, y, w, h);
            l.BackColor = Color.Transparent;
            l.ForeColor = pal.TextSecondary;
            l.Font = new Font(FontName, size, style, GraphicsUnit.Point);
            l.TextAlign = align;
            l.UseMnemonic = false;
            l.TabStop = false;
            return l;
        }

        private SoftButton MakeButton(string text, int x, int y, int w, int h, SoftButtonKind kind)
        {
            SoftButton b = new SoftButton();
            b.Text = text;
            b.Kind = kind;
            b.Bounds = UiScale.Rect(x, y, w, h);
            return b;
        }

        private void BuildUi()
        {
            // 顶部品牌区。
            lblTitle = MakeLabel("MemOpt", 74, 16, 220, 30, 16F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblSubtitle = MakeLabel("轻量、安静的后台内存整理", 75, 45, 260, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            btnSettings = MakeButton("设置", 352, 24, 104, 36, SoftButtonKind.Secondary);
            btnSettings.Glyph = SoftGlyph.Sliders;
            btnSettings.TabIndex = 5;

            // 内存卡片。
            lblMemCaption = MakeLabel("内存占用", 46, 100, 200, 20, 9.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblPercent = MakeLabel("--.-%", 44, 116, 300, 56, 30F, FontStyle.Bold, ContentAlignment.TopLeft);
            lblMemHint = MakeLabel("物理内存实时使用率", 46, 174, 280, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            memBar = new SegmentedMemoryBar();
            memBar.Bounds = UiScale.Rect(46, 200, 388, 24);
            memBar.TabStop = false;

            tickLabels = new Label[5];
            string[] tickText = new string[] { "0", "25%", "50%", "75%", "100%" };
            float[] tickX = new float[] { 46f, 143f, 240f, 337f, 434f };
            for (int i = 0; i < 5; i++)
            {
                tickLabels[i] = MakeLabel(tickText[i], (int)(tickX[i] - 20f), 227, 40, 16, 8F, FontStyle.Regular, ContentAlignment.MiddleCenter);
            }

            lblUsedCaption = MakeLabel("已用内存", 46, 257, 120, 16, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblAvailCaption = MakeLabel("可用内存", 176, 257, 120, 16, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblTotalCaption = MakeLabel("物理内存总量", 306, 257, 130, 16, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblUsedValue = MakeLabel("--", 46, 273, 120, 24, 11.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblAvailValue = MakeLabel("--", 176, 273, 120, 24, 11.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblTotalValue = MakeLabel("--", 306, 273, 130, 24, 11.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);

            btnOptimize = MakeButton("立即优化", 46, 326, 150, 44, SoftButtonKind.Primary);
            btnOptimize.Font = new Font(FontName, 10F, FontStyle.Bold, GraphicsUnit.Point);
            btnOptimize.Glyph = SoftGlyph.Play;
            btnOptimize.TabIndex = 0;
            btnOptimize.Click += delegate { ctx.OptimizeNow(true); };

            lblLastTitle = MakeLabel("上次优化", 214, 322, 200, 18, 8.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblLast = MakeLabel("暂无记录", 214, 341, 232, 40, 8.5F, FontStyle.Regular, ContentAlignment.TopLeft);

            // 底部信息条。
            lblAutoSummary = MakeLabel("自动优化已关闭", 44, 414, 294, 22, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblMode = MakeLabel("标准模式", 330, 414, 110, 22, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            // 主页面内的功能入口：优化历史与趋势、高级与维护、鸣谢榜单。
            btnHistory = MakeButton("优化历史与趋势", 36, 474, 130, 36, SoftButtonKind.Secondary);
            btnHistory.Font = new Font(FontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnHistory.TabIndex = 7;
            btnHistory.Click += delegate { ctx.OpenHistory(); };

            btnAdvanced = MakeButton("高级与维护", 175, 474, 130, 36, SoftButtonKind.Secondary);
            btnAdvanced.Font = new Font(FontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnAdvanced.TabIndex = 8;
            btnAdvanced.Click += delegate { ctx.OpenAdvanced(); };

            btnThanks = MakeButton("鸣谢榜单", 314, 474, 130, 36, SoftButtonKind.Secondary);
            btnThanks.Font = new Font(FontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnThanks.TabIndex = 9;
            btnThanks.Click += delegate
            {
                using (ThanksForm dlg = new ThanksForm(this, pal))
                {
                    dlg.ShowDialog(this);
                }
            };

            // 页脚四个快捷按钮，文字全部在各自按钮内居中。
            btnHide = MakeButton("隐藏到托盘", 36, 542, 84, 36, SoftButtonKind.Secondary);
            btnHide.Font = new Font(FontName, 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            btnHide.TabIndex = 2;
            btnHide.Click += delegate
            {
                Hide();
                ctx.NotifyMinimizedToTray();
            };

            btnExit = MakeButton("退出程序", 128, 542, 84, 36, SoftButtonKind.Secondary);
            btnExit.Font = new Font(FontName, 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            btnExit.TabIndex = 3;
            btnExit.Click += delegate { ctx.ExitApp(); };

            // “找到的片源www”中英混排，单独加宽到 120 逻辑像素，保证不省略且文字左右留白一致。
            btnOpen = MakeButton("找到的片源www", 220, 542, 120, 36, SoftButtonKind.Secondary);
            btnOpen.Font = new Font(FontName, 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            btnOpen.TabIndex = 4;
            btnOpen.Click += delegate { OpenLink("https://www.bilibili.com/video/BV1UT42167xb"); };

            btnHelp = MakeButton("赞助me!", 348, 542, 96, 36, SoftButtonKind.Secondary);
            btnHelp.Font = new Font(FontName, 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            btnHelp.TabIndex = 6;
            btnHelp.Click += delegate { OpenLink("https://afdian.com/a/Neo_L_Z"); };

            btnSettings.TabIndex = 1;
            btnSettings.Click += delegate { ctx.OpenSettings(); };

            lblFooterHint = MakeLabel("关闭窗口将最小化到托盘 · 自动优化与系统选项已移至设置",
                24, 593, 432, 18, 8F, FontStyle.Regular, ContentAlignment.MiddleCenter);

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle, btnSettings,
                lblMemCaption, lblPercent, lblMemHint, memBar,
                tickLabels[0], tickLabels[1], tickLabels[2], tickLabels[3], tickLabels[4],
                lblUsedCaption, lblAvailCaption, lblTotalCaption,
                lblUsedValue, lblAvailValue, lblTotalValue,
                btnOptimize, lblLastTitle, lblLast,
                lblAutoSummary, lblMode,
                btnHistory, btnAdvanced, btnThanks,
                btnHide, btnExit, btnOpen, btnHelp,
                lblFooterHint
            });
            ApplyLayout();
        }

        // 英文界面使用更宽的主窗口并重新排布所有控件，避免英文按钮和说明被截断；中文保持原宽度。
        private void ApplyLayout()
        {
            bool en = Loc.English;
            englishLayout = en;
            int w = en ? 640 : 480;
            ClientSize = new Size(UiScale.S(w), UiScale.S(616));
            lblTitle.Bounds = UiScale.Rect(74, 16, en ? 300 : 220, 30);
            lblSubtitle.Bounds = UiScale.Rect(75, 45, en ? 400 : 260, 18);
            btnSettings.Bounds = UiScale.Rect(en ? w - 24 - 116 : 352, 24, en ? 116 : 104, 36);
            lblMemCaption.Bounds = UiScale.Rect(46, 100, en ? 260 : 200, 20);
            lblPercent.Bounds = UiScale.Rect(44, 116, en ? 360 : 300, 56);
            lblMemHint.Bounds = UiScale.Rect(46, 174, en ? 360 : 280, 18);
            memBar.Bounds = UiScale.Rect(46, 200, w - 92, 24);
            float start = 46f;
            float end = w - 46f;
            for (int i = 0; i < 5; i++)
            {
                float center = start + (end - start) * i / 4f;
                tickLabels[i].Bounds = UiScale.Rect((int)Math.Round(center - 20f), 227, 40, 16);
            }
            int[] colX = en ? new int[] { 46, 230, 414 } : new int[] { 46, 176, 306 };
            int[] colW = en ? new int[] { 168, 168, 168 } : new int[] { 120, 120, 130 };
            lblUsedCaption.Bounds = UiScale.Rect(colX[0], 257, colW[0], 16);
            lblAvailCaption.Bounds = UiScale.Rect(colX[1], 257, colW[1], 16);
            lblTotalCaption.Bounds = UiScale.Rect(colX[2], 257, colW[2], 16);
            lblUsedValue.Bounds = UiScale.Rect(colX[0], 273, colW[0], 24);
            lblAvailValue.Bounds = UiScale.Rect(colX[1], 273, colW[1], 24);
            lblTotalValue.Bounds = UiScale.Rect(colX[2], 273, colW[2], 24);
            btnOptimize.Bounds = UiScale.Rect(46, 326, en ? 176 : 150, 44);
            lblLastTitle.Bounds = UiScale.Rect(en ? 244 : 214, 322, en ? 320 : 200, 18);
            lblLast.Bounds = UiScale.Rect(en ? 244 : 214, 341, en ? 330 : 232, 40);
            lblAutoSummary.Bounds = UiScale.Rect(44, 414, en ? 400 : 294, 22);
            lblMode.Bounds = UiScale.Rect(en ? w - 40 - 160 : 330, 414, en ? 160 : 110, 22);
            btnHistory.Bounds = UiScale.Rect(36, 474, en ? 182 : 130, 36);
            btnAdvanced.Bounds = UiScale.Rect(en ? 229 : 175, 474, en ? 182 : 130, 36);
            btnThanks.Bounds = UiScale.Rect(en ? 422 : 314, 474, en ? 182 : 130, 36);
            btnHistory.Font = new Font(FontName, en ? 8.5F : 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnAdvanced.Font = new Font(FontName, en ? 8.5F : 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnThanks.Font = new Font(FontName, en ? 8.5F : 9F, FontStyle.Regular, GraphicsUnit.Point);
            if (en)
            {
                btnHide.Bounds = UiScale.Rect(36, 542, 132, 36);
                btnExit.Bounds = UiScale.Rect(176, 542, 96, 36);
                btnOpen.Bounds = UiScale.Rect(280, 542, 168, 36);
                btnHelp.Bounds = UiScale.Rect(456, 542, 148, 36);
            }
            else
            {
                btnHide.Bounds = UiScale.Rect(36, 542, 84, 36);
                btnExit.Bounds = UiScale.Rect(128, 542, 84, 36);
                btnOpen.Bounds = UiScale.Rect(220, 542, 120, 36);
                btnHelp.Bounds = UiScale.Rect(348, 542, 96, 36);
            }
            lblFooterHint.Bounds = UiScale.Rect(24, 593, w - 48, 18);
        }

        private static void OpenLink(string url)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = url;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        private void EnsureBackdrop()
        {
            if (backdrop != null && backdropSize == ClientSize) return;
            if (backdrop != null) backdrop.Dispose();
            backdropSize = ClientSize;
            backdrop = SurfacePainter.BuildBackdrop(ClientSize, pal);
        }

        /// <summary>设置窗口修改主题/磨砂材质/进度条外观/自动优化参数后，主界面立即重新着色并刷新摘要。</summary>
        public void ApplyViewSettings()
        {
            if (IsDisposed) return;
            Settings s = ctx.Settings;
            festivalOptions = s.Festival ?? new FestivalOptions();
            festivalKind = FestivalCalendar.Active(FestivalCalendar.Now, festivalOptions);
            pal = ThemePalette.ForSettings(s).WithFestival(festivalKind);
            festivalAnimator.Configure(festivalKind, festivalOptions.ReduceMotion, false, pal.Theme == UiTheme.Dark);
            memBar.DisplayOffsetPercent = 0;
            if (festivalTimer != null)
            {
                if (FestivalNeedsTimer()) festivalTimer.Start();
                else festivalTimer.Stop();
            }
            BackColor = pal.BackgroundTop;
            // 磨砂玻璃材质带一点整体透明度；普通浅色/深色保持完全不透明。
            Opacity = pal.IsFrosted ? pal.WindowOpacity : 1.0;
            if (glow != null)
            {
                glow.Radius = pal.IsFrosted ? pal.GlowRadius + UiScale.F(45f) : 0f;
            }

            memBar.Palette = pal;
            memBar.Style = s.BarStyle;
            memBar.AnimateChanges = s.SmoothBarAnimation;

            SoftButton[] buttons = new SoftButton[] { btnSettings, btnOptimize, btnHide, btnExit, btnOpen, btnHelp, btnHistory, btnAdvanced, btnThanks };
            foreach (SoftButton b in buttons)
            {
                if (b != null) b.Palette = pal;
            }

            lblTitle.ForeColor = pal.TextPrimary;
            lblSubtitle.ForeColor = pal.TextSecondary;
            lblMemCaption.ForeColor = pal.TextSecondary;
            lblPercent.ForeColor = pal.TextPrimary;
            lblMemHint.ForeColor = pal.TextMuted;
            foreach (Label l in tickLabels) l.ForeColor = pal.TextMuted;
            lblUsedCaption.ForeColor = pal.TextMuted;
            lblAvailCaption.ForeColor = pal.TextMuted;
            lblTotalCaption.ForeColor = pal.TextMuted;
            lblUsedValue.ForeColor = pal.TextPrimary;
            lblAvailValue.ForeColor = pal.TextPrimary;
            lblTotalValue.ForeColor = pal.TextPrimary;
            lblLastTitle.ForeColor = pal.TextSecondary;
            lblLast.ForeColor = (lastResult != null && !string.IsNullOrEmpty(lastResult.Error)) ? pal.StatusDangerText : pal.TextSecondary;
            lblAutoSummary.ForeColor = pal.TextSecondary;
            lblMode.ForeColor = pal.TextMuted;
            lblFooterHint.ForeColor = pal.TextMuted;

            RefreshAutoCheckbox();

            if (backdrop != null)
            {
                backdrop.Dispose();
                backdrop = null;
            }
            EnsureBackdrop();

            if (IsHandleCreated) NativeTheme.ApplyTitleBar(Handle, pal.Theme);
            UpdateBlurBackdrop();
            Invalidate(true);
        }

        private void UpdateBlurBackdrop()
        {
            if (blurBackdrop == null) return;
            if (!IsHandleCreated || !Visible || WindowState == FormWindowState.Minimized)
            {
                blurBackdrop.HideBackdrop();
                return;
            }
            if (pal.IsFrosted && Opacity < 0.9999 && pal.FrostLevel > 0)
            {
                blurBackdrop.Strength = pal.FrostLevel / 100f;
                blurBackdrop.SyncBehind(this);
            }
            else
            {
                blurBackdrop.HideBackdrop();
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeTheme.ApplyTitleBar(Handle, pal.Theme);
            UpdateBlurBackdrop();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            UpdateBlurBackdrop();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            UpdateBlurBackdrop();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            UpdateBlurBackdrop();
        }

        protected override void OnLocationChanged(EventArgs e)
        {
            base.OnLocationChanged(e);
            if (blurBackdrop != null) UpdateBlurBackdrop();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (blurBackdrop != null) UpdateBlurBackdrop();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (backdrop == null) EnsureBackdrop();
            Graphics g = e.Graphics;
            if (backdrop != null) g.DrawImageUnscaled(backdrop, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            if (festivalKind != FestivalKind.None)
            {
                GraphicsState fstate = g.Save();
                g.ScaleTransform(u, u);
                festivalAnimator.PaintBackdrop(g, new Rectangle(0, 0, englishLayout ? 640 : 480, 616), Loc.English);
                g.Restore(fstate);
                g.SmoothingMode = SmoothingMode.AntiAlias;
            }

            float lw = englishLayout ? 640f : 480f;
            SurfacePainter.DrawLogo(g, UiScale.RectF(24f, 22f, 40f, 40f), pal);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 86f, lw - 48f, 300f), 18f * u, pal, false);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 398f, lw - 48f, 54f), 14f * u, pal, true);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 464f, lw - 48f, 56f), 16f * u, pal, false);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 532f, lw - 48f, 56f), 16f * u, pal, false);

            // 磨砂玻璃材质下，在卡片之上叠加跟随鼠标的轻微高光光晕。
            if (glow != null && pal.IsFrosted)
            {
                SurfacePainter.DrawPointerGlow(g, glow.Position, glow.Intensity, pal);
            }

            using (Pen divider = new Pen(pal.Divider, 1f * u))
            {
                g.DrawLine(divider, UiScale.F(46f), UiScale.F(314.5f), UiScale.F(lw - 46f), UiScale.F(314.5f));
            }

            // 内存状态胶囊。
            string chipText;
            Color chipBg;
            Color chipFg;
            if (!hasStats)
            {
                chipText = Loc.T("等待数据");
                chipBg = pal.Track;
                chipFg = pal.TextSecondary;
            }
            else if (currentPercent < 70.0)
            {
                chipText = Loc.T("运行平稳");
                chipBg = pal.StatusCalmBg;
                chipFg = pal.StatusCalmText;
            }
            else if (currentPercent < 85.0)
            {
                chipText = Loc.T("占用偏高");
                chipBg = pal.StatusWarnBg;
                chipFg = pal.StatusWarnText;
            }
            else
            {
                chipText = Loc.T("占用较高");
                chipBg = pal.StatusDangerBg;
                chipFg = pal.StatusDangerText;
            }
            float chipW = englishLayout ? 136f : 88f;
            float chipShift = festivalKind == FestivalKind.MidAutumn ? 68f : 0f;
            RectangleF chip = UiScale.RectF(lw - 40f - chipW - chipShift, 100f, chipW, 24f);
            using (SolidBrush cb = new SolidBrush(chipBg))
            {
                DrawUtil.FillRound(g, cb, chip, 12f * u);
            }
            using (Pen cpen = new Pen(DrawUtil.Alpha(chipFg, 40), 1f * u))
            {
                DrawUtil.DrawRound(g, cpen, new RectangleF(chip.X + 0.5f * u, chip.Y + 0.5f * u, chip.Width - 1f * u, chip.Height - 1f * u), 12f * u);
            }
            TextRenderer.DrawText(g, chipText, chipFont, Rectangle.Round(chip), chipFg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);

            // 自动优化信息条前的小圆点。
            bool admin = MemoryOptimizer.IsAdministrator();
            if (admin)
            {
                using (SolidBrush halo = new SolidBrush(DrawUtil.Alpha(pal.Accent, 45)))
                {
                    g.FillEllipse(halo, UiScale.F(29f), UiScale.F(419f), UiScale.F(12f), UiScale.F(12f));
                }
                using (SolidBrush dotBrush = new SolidBrush(pal.Accent))
                {
                    g.FillEllipse(dotBrush, UiScale.F(32f), UiScale.F(422f), UiScale.F(6f), UiScale.F(6f));
                }
            }
            else
            {
                using (SolidBrush dotBrush = new SolidBrush(pal.TextMuted))
                {
                    g.FillEllipse(dotBrush, UiScale.F(32f), UiScale.F(422f), UiScale.F(6f), UiScale.F(6f));
                }
            }

            if (festivalKind != FestivalKind.None)
            {
                RectangleF badge = FestivalBadgeRect();
                RectangleF moon = MoonRect();
                if (festivalKind == FestivalKind.MidAutumn)
                {
                    GraphicsState ms = g.Save();
                    g.ScaleTransform(u, u);
                    festivalAnimator.PaintMoon(g, new Rectangle(0, 0, englishLayout ? 640 : 480, 616));
                    g.Restore(ms);
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                }
                festivalAnimator.Paint(g, ClientRectangle, Loc.English, badge, moon);
            }
        }

        private RectangleF MoonRect()
        {
            float lw = englishLayout ? 640f : 480f;
            return UiScale.RectF(lw - 92f, 78f, 74f, 74f);
        }

        private RectangleF FestivalBadgeLogicalRect()
        {
            float lw = englishLayout ? 640f : 480f;
            float bw = englishLayout ? 152f : 90f;
            return new RectangleF(lw - 138f - bw, 42f, bw, 24f);
        }

        private RectangleF FestivalBadgeRect()
        {
            RectangleF r = FestivalBadgeLogicalRect();
            return UiScale.RectF(r.X, r.Y, r.Width, r.Height);
        }

        private void OnFestivalTick()
        {
            if (IsDisposed || festivalKind == FestivalKind.None) return;
            festivalAnimator.Update(ClientRectangle);
            if (festivalKind == FestivalKind.AprilFools)
            {
                double shown = festivalAnimator.AprilDisplay(currentPercent, FestivalCalendar.Now);
                memBar.DisplayOffsetPercent = shown - currentPercent;
            }
            if (!FestivalNeedsTimer()) festivalTimer.Stop();
            Invalidate();
        }

        private bool FestivalNeedsTimer()
        {
            if (festivalKind == FestivalKind.None || festivalOptions == null || festivalOptions.ReduceMotion) return false;
            if (festivalKind == FestivalKind.Halloween || festivalKind == FestivalKind.NationalDay || festivalKind == FestivalKind.AprilFools) return true;
            return festivalAnimator.FireworksActive || festivalAnimator.ParticleCount > 0;
        }

        /// <summary>日期跨天或节日配置变化时调用，仅在生效节日变化时重新构建外观。</summary>
        public void RefreshFestivalDate()
        {
            if (IsDisposed) return;
            FestivalOptions o = ctx.Settings.Festival ?? new FestivalOptions();
            if (FestivalCalendar.Active(FestivalCalendar.Now, o) != festivalKind) ApplyViewSettings();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left || festivalKind == FestivalKind.None) return;
            RectangleF badge = FestivalBadgeRect();
            if (badge.Contains(e.Location))
            {
                ctx.OpenFestivalSettings();
                return;
            }
            if (festivalKind == FestivalKind.MidAutumn && MoonRect().Contains(e.Location))
            {
                festivalAnimator.SpawnOsmanthus(e.Location, ClientRectangle);
                FestivalCardForm.ShowCard(this, festivalKind, Loc.English);
                if (!festivalOptions.ReduceMotion) festivalTimer.Start();
                Invalidate();
                return;
            }
            if (festivalKind == FestivalKind.Christmas)
            {
                festivalAnimator.SpawnSnow(e.Location, ClientRectangle);
                if (!festivalOptions.ReduceMotion) festivalTimer.Start();
                Invalidate();
                return;
            }
            if (festivalAnimator.FireworksActive)
            {
                festivalAnimator.SkipFireworks();
                Invalidate();
            }
        }

        /// <summary>每秒由托盘定时器在 UI 线程调用，刷新内存数据与进度条。</summary>
        public void UpdateStats(MemStatus st)
        {
            if (IsDisposed) return;
            hasStats = true;
            currentPercent = st.UsedPercent;
            memBar.Percent = st.UsedPercent;
            lblPercent.Text = st.UsedPercent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
            lblUsedValue.Text = FormatBytes(st.TotalBytes - st.AvailBytes);
            lblAvailValue.Text = FormatBytes(st.AvailBytes);
            lblTotalValue.Text = FormatBytes(st.TotalBytes);
            Invalidate(UiScale.Rect(340, 90, 110, 44));
        }

        private static string FormatBytes(ulong bytes)
        {
            long value = bytes > (ulong)long.MaxValue ? long.MaxValue : (long)bytes;
            return MemoryOptimizer.FormatSize(value);
        }

        public void SetBusy(bool busy)
        {
            if (IsDisposed) return;
            busyState = busy;
            btnOptimize.Text = busy ? Loc.T("正在优化…") : Loc.T("立即优化");
            btnOptimize.Glyph = busy ? SoftGlyph.None : SoftGlyph.Play;
            btnOptimize.Enabled = !busy;
            btnOptimize.Invalidate();
        }

        public void UpdateResult(OptimizationResult r)
        {
            if (IsDisposed) return;
            lastResult = r;
            if (!string.IsNullOrEmpty(r.Error))
            {
                lblLast.Text = Loc.T("优化失败：") + Loc.Reason(r.Error);
                lblLast.ForeColor = pal.StatusDangerText;
                return;
            }
            double mb = r.FreedBytes / (1024.0 * 1024.0);
            string freedSize = mb >= 1024.0
                ? (mb / 1024.0).ToString("0.00", CultureInfo.InvariantCulture) + " GB"
                : Math.Round(mb).ToString("0", CultureInfo.InvariantCulture) + " MB";
            string line1 = Loc.Fmt("{0:HH:mm} · 释放 {1}", r.Time, freedSize);
            string line2 = Loc.Fmt("处理 {0} 个进程", r.ProcessCount);
            if (r.FailedCount > 0) line2 += " · " + Loc.Fmt("失败 {0} 个", r.FailedCount);
            if (r.StandbyPurged || r.FileCacheCleared) line2 += Loc.T(" · 系统清理");
            lblLast.Text = line1 + "\r\n" + line2;
            lblLast.ForeColor = pal.TextSecondary;
        }

        // 多语言切换后重新翻译静态文案并刷新动态摘要（进度数字与上次结果保留）。
        public void RefreshLanguage()
        {
            if (IsDisposed) return;
            bool needLayout = englishLayout != Loc.English;
            if (needLayout) ApplyLayout();
            Loc.Apply(this);
            Text = Loc.T("MemOpt · 内存优化");
            SetBusy(busyState);
            if (lastResult != null)
            {
                UpdateResult(lastResult);
            }
            else
            {
                lblLast.Text = Loc.T("暂无记录");
                lblLast.ForeColor = pal.TextSecondary;
            }
            RefreshAutoCheckbox();
            if (needLayout)
            {
                if (backdrop != null)
                {
                    backdrop.Dispose();
                    backdrop = null;
                }
                EnsureBackdrop();
                UpdateBlurBackdrop();
            }
            Invalidate(true);
        }

        public void RefreshAutoCheckbox()
        {
            if (IsDisposed) return;
            Settings s = ctx.Settings;
            if (s.AutoPaused)
            {
                lblAutoSummary.Text = Loc.T("自动优化已暂停 · 可在设置中恢复");
            }
            else if (s.AutoOptimize)
            {
                lblAutoSummary.Text = Loc.Fmt("自动优化已开启 · 阈值 {0}% · 最短间隔 {1} 分钟", s.ThresholdPercent, s.IntervalMinutes);
            }
            else
            {
                lblAutoSummary.Text = Loc.T("自动优化已关闭 · 可在设置中开启");
            }
            lblMode.Text = Loc.T(MemoryOptimizer.IsAdministrator() ? "管理员模式" : "标准模式");
            Invalidate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!ctx.Exiting && e.CloseReason != CloseReason.WindowsShutDown && e.CloseReason != CloseReason.TaskManagerClosing)
            {
                e.Cancel = true;
                Hide();
                ctx.NotifyMinimizedToTray();
                return;
            }
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (glow != null) glow.Dispose();
                if (blurBackdrop != null) blurBackdrop.Dispose();
                if (festivalTimer != null) { festivalTimer.Stop(); festivalTimer.Dispose(); }
                if (backdrop != null)
                {
                    backdrop.Dispose();
                    backdrop = null;
                }
            }
            base.Dispose(disposing);
        }
    }
}
