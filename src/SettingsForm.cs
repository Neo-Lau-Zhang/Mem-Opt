// 设置窗口：深浅色主题与磨砂玻璃材质独立组合、玻璃调校滑块、进度条外观、自动优化与系统开机自启。
// 磨砂调校的四个滑块先在局部预览中试看，点击“应用”或“完成”后才保存并应用到窗口；
// 其余选项仍即时生效。配置统一保存到 MemOpt.exe 同目录的 MemOptSetting.ini。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace MemOpt
{
    internal sealed class SettingsForm : Form
    {
        private const string FontName = "Microsoft YaHei UI";

        private readonly TrayAppContext ctx;
        private readonly MainForm owner;
        private ThemePalette pal = ThemePalette.Get(UiTheme.Light, false);
        private readonly MouseGlow glow;
        private readonly BlurBackdrop blurBackdrop;
        private Bitmap backdrop;
        private Size backdropSize;
        private bool loading;
        private bool englishLayout;

        private PreviewTile[] themeTiles;
        private PreviewTile[] barTiles;
        private PillSwitch swGlass;
        private PillSwitch swSmoothBar;
        private SoftSlider[] sliders;
        private Label[] sliderTitles;
        private Label[] sliderValues;
        private FrostPreview frostPreview;
        // 四个滑块的待应用数值：拖动时只改这里，不写入 ctx.Settings，也不刷新真实窗口。
        private readonly int[] pending = new int[4];
        private bool slidersDirty;
        private bool appliedOnce;
        private SoftCheckBox chkAuto;
        private SoftCheckBox chkAdmin;
        private SoftCheckBox chkStartup;
        private SoftNumeric numThreshold;
        private SoftNumeric numInterval;
        private SoftNumeric numMinMb;
        private SoftButton btnReset;
        private SoftButton btnApply;
        private SoftButton btnDone;
        private SoftButton btnFestival;

        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblLanguage;
        private ComboBox cmbLanguage;
        private Label lblThemeHeading;
        private Label lblThemeHint;
        private Label lblGlassTitle;
        private Label lblGlassHint;
        private Label lblGlassHeading;
        private Label lblGlassParamsHint;
        private Label lblBarHeading;
        private Label lblBarHint;
        private Label lblSmoothBarTitle;
        private Label lblSmoothBarHint;
        private Label lblAutoHeading;
        private Label lblAutoHint;
        private Label lblThreshold;
        private Label lblThresholdSuffix;
        private Label lblInterval;
        private Label lblIntervalSuffix;
        private Label lblMinCaption;
        private Label lblMinSuffix;
        private Label lblSysHeading;
        private Label lblSysHint;
        private Label lblApplyState;

        public SettingsForm(TrayAppContext context, MainForm ownerForm)
        {
            ctx = context;
            owner = ownerForm;
            Text = "MemOpt · 设置";
            ClientSize = new Size(UiScale.S(560), UiScale.S(976));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            // 与其他功能窗口一致：独立任务栏窗口，非模态打开，可与主界面同时使用。
            ShowInTaskbar = true;
            StartPosition = FormStartPosition.CenterScreen;
            Icon = AppIcon.Get();
            Font = UiDefaults.BaseFont;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            BuildUi();
            glow = new MouseGlow(this);
            glow.Attach(this);
            blurBackdrop = new BlurBackdrop();
            LoadUiFromSettings();
            RefreshLanguage();
            ApplyPalette();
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
            lblTitle = MakeLabel("设置", 28, 16, 240, 30, 16F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblSubtitle = MakeLabel("个性化界面与优化策略 · 配置读取同目录 MemOptSetting.ini",
                29, 46, 480, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            // 界面语言：选择后立即切换并保存，主界面、托盘菜单、本窗口与已打开的功能窗口同步刷新。
            lblLanguage = MakeLabel("语言", 330, 22, 56, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleRight);
            cmbLanguage = new ComboBox();
            cmbLanguage.Name = "cmbLanguage";
            cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLanguage.FlatStyle = FlatStyle.Flat;
            cmbLanguage.Font = new Font(FontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            cmbLanguage.Bounds = UiScale.Rect(394, 18, 138, 28);
            cmbLanguage.TabIndex = 1;
            cmbLanguage.Items.Add("简体中文");
            cmbLanguage.Items.Add("English");
            cmbLanguage.SelectedIndexChanged += delegate
            {
                if (loading) return;
                string code = cmbLanguage.SelectedIndex == 1 ? "en-US" : "zh-CN";
                if (string.Equals(code, ctx.Settings.Language, StringComparison.OrdinalIgnoreCase)) return;
                ctx.SetLanguage(code);
            };

            // ----- 界面主题卡片（浅色 / 深色 + 独立磨砂玻璃开关） -----
            lblThemeHeading = MakeLabel("界面主题", 44, 86, 200, 20, 10.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblThemeHint = MakeLabel("深浅色与磨砂可自由组合", 300, 87, 216, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            string[] themeNames = new string[] { "浅色", "深色" };
            themeTiles = new PreviewTile[2];
            for (int i = 0; i < 2; i++)
            {
                PreviewTile tile = new PreviewTile();
                tile.Text = themeNames[i];
                tile.BarMode = false;
                tile.PreviewTheme = (UiTheme)i;
                tile.PreviewGlass = ctx.Settings.GlassEnabled;
                tile.Bounds = UiScale.Rect(44 + i * 244, 110, 228, 84);
                tile.TabIndex = 10 + i;
                UiTheme captured = (UiTheme)i;
                tile.Click += delegate { SelectTheme(captured); };
                themeTiles[i] = tile;
            }

            swGlass = new PillSwitch();
            swGlass.Bounds = UiScale.Rect(44, 204, 46, 26);
            swGlass.TabIndex = 12;

            lblGlassTitle = MakeLabel("磨砂玻璃材质", 98, 202, 150, 28, 9.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblGlassHint = MakeLabel("背景模糊 + 鼠标跟随高光", 232, 202, 284, 28, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            swGlass.CheckedChanged += delegate
            {
                if (loading) return;
                SelectGlass(swGlass.Checked);
            };

            // ----- 磨砂玻璃调校卡片：透明度 / 磨砂程度 / 光晕大小 / 光晕强度 -----
            lblGlassHeading = MakeLabel("磨砂玻璃调校", 44, 260, 200, 20, 10.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblGlassParamsHint = MakeLabel("拖动仅预览 · 点击“应用”后生效", 276, 261, 240, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            frostPreview = new FrostPreview();
            frostPreview.Bounds = UiScale.Rect(44, 284, 476, 58);
            frostPreview.TabIndex = 13;

            string[] sliderNames = new string[] { "透明度", "磨砂程度", "光晕大小", "光晕强度" };
            int[] sliderX = new int[] { 44, 294, 44, 294 };
            int[] sliderY = new int[] { 348, 348, 394, 394 };
            int[] sliderMin = new int[] { 0, 0, 20, 0 };
            int[] sliderMax = new int[] { 30, 100, 200, 200 };
            sliders = new SoftSlider[4];
            sliderTitles = new Label[4];
            sliderValues = new Label[4];
            for (int i = 0; i < 4; i++)
            {
                sliderTitles[i] = MakeLabel(sliderNames[i], sliderX[i], sliderY[i], 150, 16, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
                sliderValues[i] = MakeLabel("0%", sliderX[i] + 150, sliderY[i], 76, 16, 8.5F, FontStyle.Bold, ContentAlignment.MiddleRight);

                SoftSlider sl = new SoftSlider();
                sl.Minimum = sliderMin[i];
                sl.Maximum = sliderMax[i];
                sl.Value = sliderMin[i];
                sl.Bounds = UiScale.Rect(sliderX[i], sliderY[i] + 16, 226, 26);
                if (i == 1) sl.AccentStyle = SoftSliderAccentStyle.Frost;
                sl.TabIndex = 14 + i;
                int index = i;
                sl.ValueChanged += delegate
                {
                    if (loading) return;
                    OnSliderChanged(index);
                };
                sliders[i] = sl;
            }

            // ----- 内存进度条外观卡片 -----
            lblBarHeading = MakeLabel("内存进度条", 44, 468, 200, 20, 10.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblBarHint = MakeLabel("柔和四段或经典单色", 300, 469, 216, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            string[] barNames = new string[] { "柔和四段渐变", "四段纯色", "经典单色" };
            barTiles = new PreviewTile[3];
            for (int i = 0; i < 3; i++)
            {
                PreviewTile tile = new PreviewTile();
                tile.Text = barNames[i];
                tile.BarMode = true;
                tile.PreviewBarStyle = (BarStyle)i;
                tile.Bounds = UiScale.Rect(44 + i * 162, 490, 148, 84);
                tile.TabIndex = 20 + i;
                BarStyle captured = (BarStyle)i;
                tile.Click += delegate { SelectBarStyle(captured); };
                barTiles[i] = tile;
            }

            // 进度条数值变化时的平滑过渡开关（与进度条外观一起即时保存）。
            swSmoothBar = new PillSwitch();
            swSmoothBar.Bounds = UiScale.Rect(44, 586, 46, 26);
            swSmoothBar.TabIndex = 23;
            lblSmoothBarTitle = MakeLabel("平滑过渡动画", 98, 584, 180, 28, 9F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblSmoothBarHint = MakeLabel("数值变化时进度条平滑滑过", 270, 584, 246, 28, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            swSmoothBar.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.Settings.SmoothBarAnimation = swSmoothBar.Checked;
                ctx.Settings.Save();
                owner.ApplyViewSettings();
            };

            // ----- 自动优化卡片 -----
            lblAutoHeading = MakeLabel("自动优化", 44, 662, 200, 20, 10.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblAutoHint = MakeLabel("后台按阈值自动整理内存", 300, 663, 216, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            chkAuto = new SoftCheckBox();
            chkAuto.Text = "内存占用高于阈值时自动优化";
            chkAuto.Bounds = UiScale.Rect(44, 688, 460, 24);
            chkAuto.TabIndex = 30;
            chkAuto.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.Settings.AutoOptimize = chkAuto.Checked;
                ctx.Settings.Save();
                owner.RefreshAutoCheckbox();
            };

            lblThreshold = MakeLabel("阈值", 44, 720, 40, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numThreshold = new SoftNumeric();
            numThreshold.Minimum = 50;
            numThreshold.Maximum = 99;
            numThreshold.Bounds = UiScale.Rect(84, 716, 72, 30);
            numThreshold.TabIndex = 31;
            numThreshold.ValueChanged += delegate
            {
                if (loading) return;
                ctx.Settings.ThresholdPercent = numThreshold.Value;
                ctx.Settings.Save();
                owner.RefreshAutoCheckbox();
            };
            lblThresholdSuffix = MakeLabel("% 时触发", 164, 720, 70, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            lblInterval = MakeLabel("最短间隔", 262, 720, 64, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numInterval = new SoftNumeric();
            numInterval.Minimum = 1;
            numInterval.Maximum = 240;
            numInterval.Bounds = UiScale.Rect(332, 716, 72, 30);
            numInterval.TabIndex = 32;
            numInterval.ValueChanged += delegate
            {
                if (loading) return;
                ctx.Settings.IntervalMinutes = numInterval.Value;
                ctx.Settings.Save();
                owner.RefreshAutoCheckbox();
            };
            lblIntervalSuffix = MakeLabel("分钟", 412, 720, 40, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            lblMinCaption = MakeLabel("仅处理工作集 ≥", 44, 758, 104, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            numMinMb = new SoftNumeric();
            numMinMb.Minimum = 1;
            numMinMb.Maximum = 2048;
            numMinMb.Bounds = UiScale.Rect(150, 754, 72, 30);
            numMinMb.TabIndex = 33;
            numMinMb.ValueChanged += delegate
            {
                if (loading) return;
                ctx.Settings.MinProcessMB = numMinMb.Value;
                ctx.Settings.Save();
                owner.RefreshAutoCheckbox();
            };
            lblMinSuffix = MakeLabel("MB 的进程", 230, 758, 100, 22, 9F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            chkAdmin = new SoftCheckBox();
            chkAdmin.Text = "同时清理系统缓存与待机内存列表（需要管理员权限）";
            chkAdmin.Bounds = UiScale.Rect(44, 792, 460, 24);
            chkAdmin.TabIndex = 34;
            chkAdmin.CheckedChanged += delegate
            {
                if (loading) return;
                ctx.Settings.AdminFeatures = chkAdmin.Checked;
                ctx.Settings.Save();
            };

            // ----- 系统卡片 -----
            lblSysHeading = MakeLabel("系统", 44, 848, 120, 20, 10.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblSysHint = MakeLabel("登录系统后自动运行", 332, 849, 184, 18, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            chkStartup = new SoftCheckBox();
            chkStartup.Text = "开机自动启动（管理员权限，后台静默运行）";
            chkStartup.Bounds = UiScale.Rect(44, 874, 460, 24);
            chkStartup.TabIndex = 40;
            chkStartup.CheckedChanged += delegate
            {
                if (loading) return;
                bool target = chkStartup.Checked;
                try
                {
                    StartupManager.SetEnabled(target);
                    ctx.Settings.StartupInitialized = true;
                    ctx.Settings.Save();
                }
                catch (Exception ex)
                {
                    loading = true;
                    chkStartup.Checked = !target;
                    loading = false;
                    MessageBox.Show(this, Loc.T("设置开机自启失败：") + ex.Message, "MemOpt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };

            btnFestival = MakeButton("节日彩蛋…", 358, 870, 150, 32, SoftButtonKind.Secondary);
            btnFestival.Font = new Font(FontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            btnFestival.TabIndex = 41;
            // 按需求在 UI 中隐藏节日彩蛋入口；节日效果仍按日期自动运行。
            btnFestival.Visible = false;
            btnFestival.Click += delegate
            {
                ApplyPendingSliders();
                ctx.OpenFestivalSettings();
            };

            // 非管理员身份运行时（仅可能出现在测试场景），禁用需要提权的选项。
            bool isAdmin = MemoryOptimizer.IsAdministrator();
            chkAdmin.Enabled = isAdmin;
            chkStartup.Enabled = isAdmin;

            // ----- 底部按钮 -----
            btnReset = MakeButton("恢复默认", 24, 922, 108, 40, SoftButtonKind.Secondary);
            btnReset.TabIndex = 50;
            btnReset.Click += delegate { ResetDefaults(); };

            btnApply = MakeButton("应用", 140, 922, 96, 40, SoftButtonKind.Secondary);
            btnApply.TabIndex = 51;
            btnApply.Enabled = false;
            btnApply.Click += delegate { ApplyPendingSliders(); };

            lblApplyState = MakeLabel("仅预览，点击应用后生效", 244, 930, 166, 24, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            btnDone = MakeButton("完成", 416, 922, 120, 40, SoftButtonKind.Primary);
            btnDone.TabIndex = 52;
            btnDone.Click += delegate
            {
                ApplyPendingSliders();
                Close();
            };

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle, lblLanguage, cmbLanguage,
                lblThemeHeading, lblThemeHint, themeTiles[0], themeTiles[1],
                swGlass, lblGlassTitle, lblGlassHint,
                lblGlassHeading, lblGlassParamsHint,
                frostPreview,
                sliderTitles[0], sliderTitles[1], sliderTitles[2], sliderTitles[3],
                sliderValues[0], sliderValues[1], sliderValues[2], sliderValues[3],
                sliders[0], sliders[1], sliders[2], sliders[3],
                lblBarHeading, lblBarHint, barTiles[0], barTiles[1], barTiles[2],
                swSmoothBar, lblSmoothBarTitle, lblSmoothBarHint,
                lblAutoHeading, lblAutoHint, chkAuto,
                lblThreshold, numThreshold, lblThresholdSuffix,
                lblInterval, numInterval, lblIntervalSuffix,
                lblMinCaption, numMinMb, lblMinSuffix,
                chkAdmin,
                lblSysHeading, lblSysHint, chkStartup, btnFestival,
                btnReset, btnApply, lblApplyState, btnDone
            });
            AcceptButton = btnDone;
            ApplyLayout();
        }

        // 英文界面使用更宽的独立窗口并重新排布全部卡片内容；中文保持原宽度。
        private void ApplyLayout()
        {
            bool en = Loc.English;
            englishLayout = en;
            int w = en ? 760 : 560;
            ClientSize = new Size(UiScale.S(w), UiScale.S(976));
            lblTitle.Bounds = UiScale.Rect(28, 16, en ? 400 : 240, 30);
            lblSubtitle.Bounds = UiScale.Rect(29, 46, w - 58, 18);
            lblLanguage.Bounds = UiScale.Rect(en ? w - 250 : 330, 22, en ? 72 : 56, 22);
            cmbLanguage.Bounds = UiScale.Rect(en ? w - 168 : 394, 18, 138, 28);
            lblThemeHeading.Bounds = UiScale.Rect(44, 86, 260, 20);
            lblThemeHint.Bounds = UiScale.Rect(w - 44 - (en ? 300 : 216), 87, en ? 300 : 216, 18);
            for (int i = 0; i < themeTiles.Length; i++)
            {
                themeTiles[i].Bounds = en
                    ? UiScale.Rect(44 + i * 344, 110, 328, 84)
                    : UiScale.Rect(44 + i * 244, 110, 228, 84);
            }
            swGlass.Bounds = UiScale.Rect(44, 204, 46, 26);
            lblGlassTitle.Bounds = UiScale.Rect(98, 202, en ? 260 : 150, 28);
            lblGlassHint.Bounds = UiScale.Rect(w - 44 - (en ? 300 : 284), 202, en ? 300 : 284, 28);
            lblGlassHeading.Bounds = UiScale.Rect(44, 260, 280, 20);
            lblGlassParamsHint.Bounds = UiScale.Rect(w - 44 - (en ? 300 : 240), 261, en ? 300 : 240, 18);
            frostPreview.Bounds = UiScale.Rect(44, 284, w - 88, 58);
            int[] colX = en ? new int[] { 44, 394, 44, 394 } : new int[] { 44, 294, 44, 294 };
            int[] rowY = new int[] { 348, 348, 394, 394 };
            int titleW = en ? 220 : 150;
            int valueW = en ? 90 : 76;
            int sliderW = en ? 300 : 226;
            for (int i = 0; i < 4; i++)
            {
                sliderTitles[i].Bounds = UiScale.Rect(colX[i], rowY[i], titleW, 16);
                sliderValues[i].Bounds = UiScale.Rect(colX[i] + titleW, rowY[i], valueW, 16);
                sliders[i].Bounds = UiScale.Rect(colX[i], rowY[i] + 16, sliderW, 26);
            }
            lblBarHeading.Bounds = UiScale.Rect(44, 468, 260, 20);
            lblBarHint.Bounds = UiScale.Rect(w - 44 - (en ? 300 : 216), 469, en ? 300 : 216, 18);
            for (int i = 0; i < barTiles.Length; i++)
            {
                barTiles[i].Bounds = en
                    ? UiScale.Rect(44 + i * 228, 490, 216, 84)
                    : UiScale.Rect(44 + i * 162, 490, 148, 84);
            }
            swSmoothBar.Bounds = UiScale.Rect(44, 586, 46, 26);
            lblSmoothBarTitle.Bounds = UiScale.Rect(98, 584, en ? 260 : 180, 28);
            lblSmoothBarHint.Bounds = UiScale.Rect(w - 44 - (en ? 320 : 246), 584, en ? 320 : 246, 28);
            lblAutoHeading.Bounds = UiScale.Rect(44, 662, 280, 20);
            lblAutoHint.Bounds = UiScale.Rect(w - 44 - (en ? 320 : 216), 663, en ? 320 : 216, 18);
            chkAuto.Bounds = UiScale.Rect(44, 688, w - 88, 24);
            if (en)
            {
                lblThreshold.Bounds = UiScale.Rect(44, 720, 86, 22);
                numThreshold.Bounds = UiScale.Rect(134, 716, 72, 30);
                lblThresholdSuffix.Bounds = UiScale.Rect(214, 720, 88, 22);
                lblInterval.Bounds = UiScale.Rect(342, 720, 96, 22);
                numInterval.Bounds = UiScale.Rect(442, 716, 72, 30);
                lblIntervalSuffix.Bounds = UiScale.Rect(522, 720, 60, 22);
                lblMinCaption.Bounds = UiScale.Rect(44, 758, 230, 22);
                numMinMb.Bounds = UiScale.Rect(278, 754, 72, 30);
                lblMinSuffix.Bounds = UiScale.Rect(358, 758, 200, 22);
            }
            else
            {
                lblThreshold.Bounds = UiScale.Rect(44, 720, 40, 22);
                numThreshold.Bounds = UiScale.Rect(84, 716, 72, 30);
                lblThresholdSuffix.Bounds = UiScale.Rect(164, 720, 70, 22);
                lblInterval.Bounds = UiScale.Rect(262, 720, 64, 22);
                numInterval.Bounds = UiScale.Rect(332, 716, 72, 30);
                lblIntervalSuffix.Bounds = UiScale.Rect(412, 720, 40, 22);
                lblMinCaption.Bounds = UiScale.Rect(44, 758, 104, 22);
                numMinMb.Bounds = UiScale.Rect(150, 754, 72, 30);
                lblMinSuffix.Bounds = UiScale.Rect(230, 758, 100, 22);
            }
            chkAdmin.Bounds = UiScale.Rect(44, 792, w - 88, 24);
            lblSysHeading.Bounds = UiScale.Rect(44, 848, 200, 20);
            lblSysHint.Bounds = UiScale.Rect(w - 44 - (en ? 300 : 184), 849, en ? 300 : 184, 18);
            chkStartup.Bounds = UiScale.Rect(44, 874, w - 88 - 160, 24);
            btnFestival.Bounds = UiScale.Rect(w - 44 - 150, 870, 150, 32);
            if (en)
            {
                btnReset.Bounds = UiScale.Rect(24, 922, 132, 40);
                btnApply.Bounds = UiScale.Rect(168, 922, 96, 40);
                lblApplyState.Bounds = UiScale.Rect(272, 930, 300, 24);
                btnDone.Bounds = UiScale.Rect(w - 24 - 120, 922, 120, 40);
            }
            else
            {
                btnReset.Bounds = UiScale.Rect(24, 922, 108, 40);
                btnApply.Bounds = UiScale.Rect(140, 922, 96, 40);
                lblApplyState.Bounds = UiScale.Rect(244, 930, 166, 24);
                btnDone.Bounds = UiScale.Rect(416, 922, 120, 40);
            }
        }

        private void UpdateSliderLabels()
        {
            string[] values = new string[]
            {
                pending[0].ToString(CultureInfo.InvariantCulture) + "%",
                pending[1].ToString(CultureInfo.InvariantCulture) + "%",
                pending[2].ToString(CultureInfo.InvariantCulture) + "%",
                pending[3].ToString(CultureInfo.InvariantCulture) + "%"
            };
            for (int i = 0; i < 4; i++)
            {
                sliderValues[i].Text = values[i];
            }
        }

        private int ActiveValue(int index)
        {
            Settings s = ctx.Settings;
            switch (index)
            {
                case 0: return s.TransparencyPercent;
                case 1: return s.FrostLevel;
                case 2: return s.GlowSizePercent;
                default: return s.GlowStrengthPercent;
            }
        }

        private void SetActiveValue(int index, int val)
        {
            Settings s = ctx.Settings;
            switch (index)
            {
                case 0: s.TransparencyPercent = val; break;
                case 1: s.FrostLevel = val; break;
                case 2: s.GlowSizePercent = val; break;
                default: s.GlowStrengthPercent = val; break;
            }
        }

        private void LoadUiFromSettings()
        {
            loading = true;
            Settings s = ctx.Settings;
            chkAuto.Checked = s.AutoOptimize;
            numThreshold.Value = s.ThresholdPercent;
            numInterval.Value = s.IntervalMinutes;
            numMinMb.Value = s.MinProcessMB;
            chkAdmin.Checked = s.AdminFeatures;
            swGlass.Checked = s.GlassEnabled;
            swSmoothBar.Checked = s.SmoothBarAnimation;
            for (int i = 0; i < 4; i++)
            {
                pending[i] = ActiveValue(i);
                sliders[i].Value = pending[i];
            }
            try
            {
                chkStartup.Checked = StartupManager.IsEnabled();
            }
            catch
            {
                chkStartup.Checked = false;
            }
            loading = false;
            slidersDirty = false;
            appliedOnce = false;
            UpdateTileSelection();
            UpdateSliderLabels();
            UpdateDirtyState();
            if (frostPreview != null)
            {
                frostPreview.FrostLevel = pending[1];
                frostPreview.Invalidate();
            }
        }

        private void UpdateTileSelection()
        {
            Settings s = ctx.Settings;
            for (int i = 0; i < themeTiles.Length; i++)
            {
                themeTiles[i].Selected = (int)s.Theme == i;
                themeTiles[i].PreviewGlass = s.GlassEnabled;
                themeTiles[i].Invalidate();
            }
            for (int i = 0; i < barTiles.Length; i++)
            {
                barTiles[i].Selected = (int)s.BarStyle == i;
            }
        }

        private void OnSliderChanged(int index)
        {
            // 拖动期间只更新待应用数值、标签与局部预览，真实窗口与配置文件保持不变。
            pending[index] = sliders[index].Value;
            UpdateSliderLabels();
            if (index == 1 && frostPreview != null)
            {
                frostPreview.FrostLevel = pending[1];
            }
            UpdateDirtyState();
        }

        private void UpdateDirtyState()
        {
            bool dirty = false;
            for (int i = 0; i < 4; i++)
            {
                if (pending[i] != ActiveValue(i))
                {
                    dirty = true;
                    break;
                }
            }
            slidersDirty = dirty;
            if (btnApply != null)
            {
                btnApply.Enabled = dirty;
                btnApply.Invalidate();
            }
            if (lblApplyState != null)
            {
                if (dirty)
                {
                    lblApplyState.Text = Loc.T("● 有待应用的修改");
                    lblApplyState.ForeColor = pal.Accent;
                }
                else
                {
                    lblApplyState.Text = Loc.T(appliedOnce ? "● 已应用并保存" : "仅预览，点击应用后生效");
                    lblApplyState.ForeColor = appliedOnce ? pal.TextSecondary : pal.TextMuted;
                }
            }
        }

        // 多语言切换后刷新本窗口：重译静态文案、语言选择项及动态预览状态。
        public void RefreshLanguage()
        {
            if (IsDisposed) return;
            bool needLayout = englishLayout != Loc.English;
            if (needLayout) ApplyLayout();
            loading = true;
            cmbLanguage.Items.Clear();
            cmbLanguage.Items.Add("简体中文");
            cmbLanguage.Items.Add("English");
            cmbLanguage.SelectedIndex = string.Equals(ctx.Settings.Language, "en-US", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            loading = false;
            Loc.Apply(this);
            Text = Loc.T("MemOpt · 设置");
            if (frostPreview != null) frostPreview.Invalidate();
            UpdateSliderLabels();
            UpdateDirtyState();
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

        public void ReloadFromSettings()
        {
            if (IsDisposed) return;
            LoadUiFromSettings();
            RefreshLanguage();
            ApplyPalette();
        }

        private void ApplyPendingSliders()
        {
            if (!slidersDirty) return;
            for (int i = 0; i < 4; i++)
            {
                SetActiveValue(i, pending[i]);
            }
            ctx.Settings.Save();
            appliedOnce = true;
            UpdateDirtyState();
            ApplyPalette();
            owner.ApplyViewSettings();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 通过标题栏关闭或按 Esc 时也视同“完成”：先应用待应用的滑块修改，避免静默丢失。
            if (slidersDirty)
            {
                ApplyPendingSliders();
            }
            base.OnFormClosing(e);
        }

        private void SelectTheme(UiTheme theme)
        {
            if (ctx.Settings.Theme == theme) return;
            ctx.Settings.Theme = theme;
            ctx.Settings.Save();
            UpdateTileSelection();
            ApplyPalette();
            owner.ApplyViewSettings();
        }

        private void SelectGlass(bool enabled)
        {
            if (ctx.Settings.GlassEnabled == enabled) return;
            ctx.Settings.GlassEnabled = enabled;
            ctx.Settings.Save();
            loading = true;
            swGlass.Checked = enabled;
            loading = false;
            UpdateTileSelection();
            ApplyPalette();
            owner.ApplyViewSettings();
        }

        private void SelectBarStyle(BarStyle style)
        {
            if (ctx.Settings.BarStyle == style) return;
            ctx.Settings.BarStyle = style;
            ctx.Settings.Save();
            UpdateTileSelection();
            owner.ApplyViewSettings();
            Invalidate(true);
        }

        private void ResetDefaults()
        {
            Settings s = ctx.Settings;
            s.Theme = UiTheme.Light;
            s.GlassEnabled = true;
            s.BarStyle = BarStyle.PastelGradient;
            s.TransparencyPercent = 5;
            s.FrostLevel = 45;
            s.GlowSizePercent = 100;
            s.GlowStrengthPercent = 100;
            s.AutoOptimize = true;
            s.ThresholdPercent = 85;
            s.IntervalMinutes = 15;
            s.MinProcessMB = 20;
            s.AdminFeatures = true;
            s.SmoothBarAnimation = true;
            s.Save();

            LoadUiFromSettings();
            ApplyPalette();
            owner.ApplyViewSettings();
        }

        private void EnsureBackdrop()
        {
            if (backdrop != null && backdropSize == ClientSize) return;
            if (backdrop != null) backdrop.Dispose();
            backdropSize = ClientSize;
            backdrop = SurfacePainter.BuildBackdrop(ClientSize, pal);
        }

        private void ApplyPalette()
        {
            Settings s = ctx.Settings;
            pal = ThemePalette.ForSettings(s);
            BackColor = pal.BackgroundTop;
            Opacity = pal.IsFrosted ? pal.WindowOpacity : 1.0;

            lblTitle.ForeColor = pal.TextPrimary;
            lblSubtitle.ForeColor = pal.TextSecondary;
            if (lblLanguage != null) lblLanguage.ForeColor = pal.TextSecondary;
            if (cmbLanguage != null)
            {
                cmbLanguage.BackColor = pal.CardFill;
                cmbLanguage.ForeColor = pal.TextPrimary;
            }
            lblThemeHeading.ForeColor = pal.TextPrimary;
            lblThemeHint.ForeColor = pal.TextMuted;
            lblGlassTitle.ForeColor = pal.TextPrimary;
            lblGlassHint.ForeColor = pal.TextMuted;
            lblGlassHeading.ForeColor = pal.TextPrimary;
            lblGlassParamsHint.ForeColor = pal.TextMuted;
            lblBarHeading.ForeColor = pal.TextPrimary;
            lblBarHint.ForeColor = pal.TextMuted;
            lblSmoothBarTitle.ForeColor = pal.TextPrimary;
            lblSmoothBarHint.ForeColor = pal.TextMuted;
            lblAutoHeading.ForeColor = pal.TextPrimary;
            lblAutoHint.ForeColor = pal.TextMuted;
            lblThreshold.ForeColor = pal.TextSecondary;
            lblThresholdSuffix.ForeColor = pal.TextSecondary;
            lblInterval.ForeColor = pal.TextSecondary;
            lblIntervalSuffix.ForeColor = pal.TextSecondary;
            lblMinCaption.ForeColor = pal.TextSecondary;
            lblMinSuffix.ForeColor = pal.TextSecondary;
            lblSysHeading.ForeColor = pal.TextPrimary;
            lblSysHint.ForeColor = pal.TextMuted;

            foreach (PreviewTile t in themeTiles)
            {
                t.Palette = pal;
                t.PreviewGlass = s.GlassEnabled;
                t.Invalidate();
            }
            foreach (PreviewTile t in barTiles)
            {
                t.Palette = pal;
                t.Invalidate();
            }
            swGlass.Palette = pal;
            swSmoothBar.Palette = pal;
            frostPreview.Palette = pal;
            frostPreview.FrostLevel = pending[1];
            frostPreview.Enabled = pal.IsFrosted;
            for (int i = 0; i < 4; i++)
            {
                sliders[i].Enabled = pal.IsFrosted;
                sliders[i].Palette = pal;
                sliderTitles[i].ForeColor = pal.IsFrosted ? pal.TextSecondary : pal.TextMuted;
                sliderValues[i].ForeColor = pal.IsFrosted ? pal.TextPrimary : pal.TextMuted;
            }
            chkAuto.Palette = pal;
            chkAdmin.Palette = pal;
            chkStartup.Palette = pal;
            numThreshold.Palette = pal;
            numInterval.Palette = pal;
            numMinMb.Palette = pal;
            btnReset.Palette = pal;
            btnApply.Palette = pal;
            btnDone.Palette = pal;
            if (glow != null)
            {
                glow.Radius = pal.IsFrosted ? pal.GlowRadius + UiScale.F(45f) : 0f;
            }

            if (backdrop != null)
            {
                backdrop.Dispose();
                backdrop = null;
            }
            EnsureBackdrop();
            if (IsHandleCreated) NativeTheme.ApplyTitleBar(Handle, pal.Theme);
            UpdateBlurBackdrop();
            UpdateDirtyState();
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

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (blurBackdrop != null) blurBackdrop.HideBackdrop();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (backdrop == null) EnsureBackdrop();
            Graphics g = e.Graphics;
            if (backdrop != null) g.DrawImageUnscaled(backdrop, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;

            float lw = englishLayout ? 760f : 560f;
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 74f, lw - 48f, 168f), 18f * u, pal, false);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 250f, lw - 48f, 198f), 18f * u, pal, false);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 456f, lw - 48f, 184f), 18f * u, pal, false);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 648f, lw - 48f, 180f), 18f * u, pal, false);
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 836f, lw - 48f, 74f), 16f * u, pal, false);

            if (glow != null && pal.IsFrosted)
            {
                SurfacePainter.DrawPointerGlow(g, glow.Position, glow.Intensity, pal);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (glow != null) glow.Dispose();
                if (blurBackdrop != null) blurBackdrop.Dispose();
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
