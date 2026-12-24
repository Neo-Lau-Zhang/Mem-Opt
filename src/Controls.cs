// 自绘控件：柔和圆角按钮、分段内存条、复选框、数值输入、选项卡片。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace MemOpt
{
    internal enum SoftButtonKind
    {
        Primary = 0,
        Secondary = 1,
        Ghost = 2
    }

    internal enum SoftGlyph
    {
        None = 0,
        Sliders = 1,
        Play = 2
    }

    /// <summary>ThemePalette 的浅色默认值，供设计期或尚未设置调色板的控件使用。</summary>
    internal static class UiDefaults
    {
        public static readonly Font BaseFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font SmallFont = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
        public static readonly Font BoldFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold, GraphicsUnit.Point);
    }

    /// <summary>圆角按钮：支持主按钮/次按钮/幽灵按钮，带浅色悬停与按压效果。</summary>
    internal sealed class SoftButton : Control, IButtonControl
    {
        private SoftButtonKind kind = SoftButtonKind.Secondary;
        private SoftGlyph glyph = SoftGlyph.None;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);
        private bool hover;
        private bool pressed;
        private DialogResult dialogResult = DialogResult.None;

        public DialogResult DialogResult
        {
            get { return dialogResult; }
            set { dialogResult = value; }
        }

        public void NotifyDefault(bool value)
        {
            Invalidate();
        }

        public void PerformClick()
        {
            if (CanSelect && Enabled) OnClick(EventArgs.Empty);
        }

        public SoftButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Font = UiDefaults.BaseFont;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        public SoftButtonKind Kind
        {
            get { return kind; }
            set { kind = value; Invalidate(); }
        }

        public SoftGlyph Glyph
        {
            get { return glyph; }
            set { glyph = value; Invalidate(); }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            RectangleF r = new RectangleF(0.5f * u, 0.5f * u, Width - 1f * u, Height - 1f * u);
            float radius = Math.Min(11f * u, Math.Min(r.Width, r.Height) / 2f - 0.5f * u);

            Color fill;
            Color border;
            Color text;
            bool showBorder = true;

            if (kind == SoftButtonKind.Primary)
            {
                fill = palette.Accent;
                if (hover) fill = DrawUtil.Blend(palette.Accent, Color.White, 0.10f);
                if (pressed) fill = palette.AccentDark;
                border = DrawUtil.Alpha(palette.AccentDark, 90);
                text = palette.AccentText;
            }
            else if (kind == SoftButtonKind.Ghost)
            {
                fill = pressed ? palette.SecondaryBorder : (hover ? palette.GhostHover : Color.Transparent);
                border = Color.Transparent;
                showBorder = false;
                text = palette.TextSecondary;
            }
            else
            {
                fill = palette.SecondaryFill;
                if (hover) fill = palette.SecondaryHover;
                if (pressed) fill = palette.SecondaryBorder;
                border = palette.SecondaryBorder;
                text = palette.TextPrimary;
            }

            if (!Enabled)
            {
                fill = kind == SoftButtonKind.Primary ? DrawUtil.Blend(palette.Track, palette.BackgroundBottom, 0.35f) : palette.CardFillAlt;
                border = palette.CardBorder;
                text = palette.TextMuted;
            }

            if (fill.A > 0)
            {
                using (SolidBrush b = new SolidBrush(fill))
                {
                    DrawUtil.FillRound(g, b, r, radius);
                }
            }
            if (showBorder || Focused)
            {
                Color bc = Focused && Enabled ? DrawUtil.Alpha(palette.Accent, 190) : border;
                using (Pen pen = new Pen(bc, Focused ? 1.4f * u : 1f * u))
                {
                    DrawUtil.DrawRound(g, pen, r, radius);
                }
            }

            // 图标与文字整体居中排布。
            Size textSize = TextRenderer.MeasureText(Text ?? string.Empty, Font, Size.Empty, TextFormatFlags.NoPadding);
            int iconSide = UiScale.S(14f);
            int iconW = glyph == SoftGlyph.None ? 0 : iconSide;
            int gap = glyph != SoftGlyph.None && !string.IsNullOrEmpty(Text) ? UiScale.S(6f) : 0;
            int total = iconW + gap + textSize.Width;
            int startX = (Width - total) / 2;
            if (glyph != SoftGlyph.None)
            {
                DrawGlyph(g, glyph, new RectangleF(startX, (Height - iconSide) / 2f, iconSide, iconSide), text);
            }
            if (!string.IsNullOrEmpty(Text))
            {
                if (glyph == SoftGlyph.None)
                {
                    // 纯文字按钮直接在整个按钮矩形内水平居中，避免中文与英文混排时测量偏差造成偏移。
                    Rectangle textRect = new Rectangle(UiScale.S(4f), 0, Width - UiScale.S(8f), Height);
                    TextRenderer.DrawText(g, Text, Font, textRect, text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                        TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
                else
                {
                    Rectangle textRect = new Rectangle(startX + iconW + gap, 0, Width - (startX + iconW + gap), Height);
                    TextRenderer.DrawText(g, Text, Font, textRect, text,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
                }
            }
        }

        private void DrawGlyph(Graphics g, SoftGlyph which, RectangleF r, Color color)
        {
            float k = r.Width / 14f;
            using (Pen pen = new Pen(color, 1.5f * k))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                if (which == SoftGlyph.Sliders)
                {
                    float[] ys = new float[] { r.Y + 3.2f * k, r.Y + 7f * k, r.Y + 10.8f * k };
                    float[] kx = new float[] { r.X + 4.4f * k, r.X + 9.6f * k, r.X + 5.8f * k };
                    for (int i = 0; i < 3; i++)
                    {
                        g.DrawLine(pen, r.X + 0.5f * k, ys[i], r.X + 13.5f * k, ys[i]);
                    }
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            g.FillEllipse(b, kx[i] - 2f * k, ys[i] - 2f * k, 4f * k, 4f * k);
                        }
                    }
                }
                else if (which == SoftGlyph.Play)
                {
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        PointF[] tri = new PointF[]
                        {
                            new PointF(r.X + 3.5f * k, r.Y + 2f * k),
                            new PointF(r.X + 12f * k, r.Y + 7f * k),
                            new PointF(r.X + 3.5f * k, r.Y + 12f * k)
                        };
                        g.FillPolygon(b, tri);
                    }
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { pressed = true; Focus(); Invalidate(); }
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (pressed) { pressed = false; Invalidate(); }
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { hover = false; pressed = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }
    }

    /// <summary>内存进度条：将绘制委托给 BarRenderer，便于主界面与设置预览保持一致。</summary>
    internal sealed class SegmentedMemoryBar : Control
    {
        private double percent;
        private double displayedPercent;
        private double displayOffsetPercent;
        private bool hasDisplayed;
        private bool animateChanges = true;
        private readonly Timer animTimer;
        private long lastTickMs;
        private BarStyle style = BarStyle.PastelGradient;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light);

        public SegmentedMemoryBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            animTimer = new Timer();
            animTimer.Interval = 15;
            animTimer.Tick += delegate { OnAnimationTick(); };
        }

        public double Percent
        {
            get { return percent; }
            set
            {
                double v = Math.Max(0.0, Math.Min(100.0, value));
                if (Math.Abs(v - percent) > 0.001)
                {
                    percent = v;
                    if (!animateChanges || !hasDisplayed || !Visible || !IsHandleCreated)
                    {
                        displayedPercent = v;
                        hasDisplayed = true;
                        animTimer.Stop();
                        Invalidate();
                    }
                    else
                    {
                        if (!animTimer.Enabled) lastTickMs = Environment.TickCount;
                        animTimer.Start();
                    }
                }
            }
        }

        /// <summary>当前实际绘制出来的百分比（动画过程中位于旧值与新值之间）。</summary>
        public double DisplayedPercent
        {
            get { return displayedPercent; }
        }

        /// <summary>仅影响绘制位置的节日视觉偏移，不改变真实百分比。</summary>
        public double DisplayOffsetPercent
        {
            get { return displayOffsetPercent; }
            set
            {
                if (Math.Abs(displayOffsetPercent - value) < 0.001) return;
                displayOffsetPercent = value;
                Invalidate();
            }
        }

        /// <summary>开启后数值变化会平滑滑向新值；关闭时立即跳到新值。</summary>
        public bool AnimateChanges
        {
            get { return animateChanges; }
            set
            {
                if (animateChanges == value) return;
                animateChanges = value;
                if (!value)
                {
                    animTimer.Stop();
                    displayedPercent = percent;
                    hasDisplayed = true;
                    Invalidate();
                }
            }
        }

        private void OnAnimationTick()
        {
            long now = Environment.TickCount;
            double dt = (now - lastTickMs) / 1000.0;
            lastTickMs = now;
            if (dt <= 0) return;
            if (dt > 0.1) dt = 0.1;
            double diff = percent - displayedPercent;
            if (Math.Abs(diff) < 0.03)
            {
                displayedPercent = percent;
                animTimer.Stop();
            }
            else
            {
                // 指数缓动：越接近目标越慢，看起来像柔和地“滑过去”。
                displayedPercent += diff * (1.0 - Math.Exp(-dt / 0.16));
                if (Math.Abs(percent - displayedPercent) < 0.05)
                {
                    displayedPercent = percent;
                    animTimer.Stop();
                }
            }
            Invalidate();
        }

        public BarStyle Style
        {
            get { return style; }
            set { style = value; Invalidate(); }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            float u = UiScale.Factor;
            double paintPercent = Math.Max(0.0, Math.Min(100.0, displayedPercent + displayOffsetPercent));
            BarRenderer.Paint(e.Graphics, new RectangleF(1f * u, 1f * u, Width - 2f * u, Height - 2f * u), paintPercent, style, palette);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>圆角复选框，勾选标记与框体均为自绘。</summary>
    internal sealed class SoftCheckBox : Control
    {
        private bool isChecked;
        private bool hover;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);

        public event EventHandler CheckedChanged;

        public SoftCheckBox()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Font = UiDefaults.BaseFont;
            Cursor = Cursors.Hand;
            TabStop = true;
            Height = UiScale.S(24);
        }

        public bool Checked
        {
            get { return isChecked; }
            set
            {
                if (isChecked != value)
                {
                    isChecked = value;
                    Invalidate();
                    EventHandler handler = CheckedChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float u = UiScale.Factor;
            float boxSize = UiScale.F(18f);
            RectangleF box = new RectangleF(1f * u, (Height - boxSize) / 2f, boxSize, boxSize);
            Color fill = isChecked ? palette.Accent : palette.FieldFill;
            Color border = isChecked ? palette.Accent : (hover ? DrawUtil.Blend(palette.FieldBorder, palette.Accent, 0.45f) : palette.FieldBorder);
            if (!Enabled)
            {
                fill = isChecked ? palette.Track : palette.CardFillAlt;
                border = palette.CardBorder;
            }
            using (SolidBrush b = new SolidBrush(fill))
            {
                DrawUtil.FillRound(g, b, box, 5.5f * u);
            }
            using (Pen pen = new Pen(border, 1f * u))
            {
                DrawUtil.DrawRound(g, pen, box, 5.5f * u);
            }
            if (isChecked)
            {
                using (Pen check = new Pen(Enabled ? palette.AccentText : palette.TextMuted, 1.9f * u))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    check.LineJoin = LineJoin.Round;
                    PointF[] pts = new PointF[]
                    {
                        new PointF(box.X + 4.2f * u, box.Y + 9.3f * u),
                        new PointF(box.X + 7.6f * u, box.Y + 12.6f * u),
                        new PointF(box.X + 13.6f * u, box.Y + 5.8f * u)
                    };
                    g.DrawLines(check, pts);
                }
            }
            if (Focused && Enabled)
            {
                using (Pen fp = new Pen(DrawUtil.Alpha(palette.Accent, 150), 1f * u))
                {
                    fp.DashStyle = DashStyle.Dot;
                    DrawUtil.DrawRound(g, fp, new RectangleF(box.X - 2f * u, box.Y - 2f * u, box.Width + 4f * u, box.Height + 4f * u), 7f * u);
                }
            }
            Color textColor = Enabled ? (isChecked ? palette.TextPrimary : palette.TextSecondary) : palette.TextMuted;
            int textX = UiScale.S(30f);
            Rectangle textRect = new Rectangle(textX, 0, Math.Max(0, Width - textX - UiScale.S(4f)), Height);
            TextRenderer.DrawText(g, Text ?? string.Empty, Font, textRect, textColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        protected override void OnClick(EventArgs e)
        {
            if (Enabled) Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                if (Enabled) Checked = !Checked;
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
    }

    /// <summary>圆角数字输入框：内嵌无边框 TextBox，右侧自带上下微调箭头。</summary>
    internal sealed class SoftNumeric : Control
    {
        private readonly TextBox box;
        private int value;
        private int minimum = 1;
        private int maximum = 999;
        private int hotArrow; // 0 无, 1 上, 2 下
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);

        public event EventHandler ValueChanged;

        public SoftNumeric()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Color.Transparent;
            Font = UiDefaults.BaseFont;
            Size = new Size(UiScale.S(72f), UiScale.S(30f));

            box = new TextBox();
            box.BorderStyle = BorderStyle.None;
            box.TextAlign = HorizontalAlignment.Center;
            box.Font = UiDefaults.BaseFont;
            box.BackColor = palette.FieldFill;
            box.ForeColor = palette.TextPrimary;
            box.Text = value.ToString(CultureInfo.InvariantCulture);
            box.TabStop = true;
            box.TextChanged += OnBoxTextChanged;
            box.KeyDown += OnBoxKeyDown;
            box.LostFocus += delegate { CommitText(); Invalidate(); };
            box.GotFocus += delegate { Invalidate(); };
            box.MouseWheel += OnBoxMouseWheel;
            Controls.Add(box);
            LayoutBox();
        }

        public int Value
        {
            get { return value; }
            set
            {
                int v = Math.Max(minimum, Math.Min(maximum, value));
                if (v != this.value)
                {
                    this.value = v;
                    box.Text = v.ToString(CultureInfo.InvariantCulture);
                    Invalidate();
                    EventHandler handler = ValueChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public int Minimum
        {
            get { return minimum; }
            set { minimum = value; if (this.value < minimum) Value = minimum; }
        }

        public int Maximum
        {
            get { return maximum; }
            set { maximum = value; if (this.value > maximum) Value = maximum; }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set
            {
                palette = value;
                box.BackColor = palette.FieldFill;
                box.ForeColor = palette.TextPrimary;
                Invalidate();
            }
        }

        private void LayoutBox()
        {
            float u = UiScale.Factor;
            int boxWidth = Math.Max(10, Width - UiScale.S(26f));
            box.Width = boxWidth;
            box.Location = new Point(UiScale.S(5f), (Height - box.Height) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (box != null) LayoutBox();
        }

        private void OnBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                CommitText();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Up)
            {
                Value = value + 1;
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Down)
            {
                Value = value - 1;
                e.Handled = true;
            }
        }

        private void OnBoxTextChanged(object sender, EventArgs e)
        {
            int parsed;
            if (int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                if (parsed >= minimum && parsed <= maximum && parsed != value)
                {
                    value = parsed;
                    EventHandler handler = ValueChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        private void OnBoxMouseWheel(object sender, MouseEventArgs e)
        {
            Value = value + (e.Delta > 0 ? 1 : -1);
        }

        private void CommitText()
        {
            int parsed;
            if (int.TryParse(box.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                parsed = Math.Max(minimum, Math.Min(maximum, parsed));
                bool changed = parsed != value;
                value = parsed;
                box.Text = value.ToString(CultureInfo.InvariantCulture);
                if (changed)
                {
                    EventHandler handler = ValueChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
            else
            {
                box.Text = value.ToString(CultureInfo.InvariantCulture);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            RectangleF r = new RectangleF(0.5f * u, 0.5f * u, Width - 1f * u, Height - 1f * u);
            using (SolidBrush b = new SolidBrush(palette.FieldFill))
            {
                DrawUtil.FillRound(g, b, r, 9f * u);
            }
            Color borderColor = box.Focused ? palette.Accent : (hotArrow != 0 ? DrawUtil.Blend(palette.FieldBorder, palette.Accent, 0.4f) : palette.FieldBorder);
            using (Pen pen = new Pen(borderColor, (box.Focused ? 1.4f : 1f) * u))
            {
                DrawUtil.DrawRound(g, pen, r, 9f * u);
            }

            // 上下箭头区域。
            float cx = Width - UiScale.F(13f);
            float mid = Height / 2f;
            DrawArrow(g, cx, mid - UiScale.F(4.2f), true, hotArrow == 1 ? palette.Accent : palette.TextSecondary);
            DrawArrow(g, cx, mid + UiScale.F(4.2f), false, hotArrow == 2 ? palette.Accent : palette.TextSecondary);
        }

        private void DrawArrow(Graphics g, float cx, float cy, bool up, Color color)
        {
            float u = UiScale.Factor;
            using (Pen pen = new Pen(color, 1.5f * u))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                if (up)
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 3.4f * u, cy + 1.6f * u), new PointF(cx, cy - 1.8f * u), new PointF(cx + 3.4f * u, cy + 1.6f * u) });
                else
                    g.DrawLines(pen, new PointF[] { new PointF(cx - 3.4f * u, cy - 1.6f * u), new PointF(cx, cy + 1.8f * u), new PointF(cx + 3.4f * u, cy - 1.6f * u) });
            }
        }

        private int ArrowAt(int x, int y)
        {
            if (x < Width - UiScale.S(24f)) return 0;
            return y < Height / 2 ? 1 : 2;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int arrow = ArrowAt(e.X, e.Y);
            if (arrow != hotArrow)
            {
                hotArrow = arrow;
                Cursor = arrow != 0 ? Cursors.Hand : Cursors.IBeam;
                Invalidate();
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (hotArrow != 0)
            {
                hotArrow = 0;
                Cursor = Cursors.Default;
                Invalidate();
            }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int arrow = ArrowAt(e.X, e.Y);
                if (arrow == 1)
                {
                    Value = value + 1;
                    return;
                }
                if (arrow == 2)
                {
                    Value = value - 1;
                    return;
                }
                box.Focus();
                box.SelectAll();
            }
            base.OnMouseDown(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            box.Enabled = Enabled;
            Invalidate();
            base.OnEnabledChanged(e);
        }

        public void SelectAllText()
        {
            box.Focus();
            box.SelectAll();
        }
    }

    /// <summary>选项卡片：用于设置页的主题预览与进度条外观预览。</summary>
    internal sealed class OptionTile : Control
    {
        private bool selected;
        private bool hover;
        private bool barTile;
        private UiTheme previewTheme = UiTheme.Light;
        private BarStyle previewBarStyle = BarStyle.PastelGradient;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light);

        public OptionTile()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Font = UiDefaults.SmallFont;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(148, 96);
        }

        public bool Selected
        {
            get { return selected; }
            set { selected = value; Invalidate(); }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        public bool BarTile
        {
            get { return barTile; }
            set { barTile = value; Invalidate(); }
        }

        public UiTheme PreviewTheme
        {
            get { return previewTheme; }
            set { previewTheme = value; Invalidate(); }
        }

        public BarStyle PreviewBarStyle
        {
            get { return previewBarStyle; }
            set { previewBarStyle = value; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);

            Color tileFill = selected ? palette.AccentSoft : palette.CardFillAlt;
            if (hover && !selected) tileFill = palette.SecondaryHover;
            if (hover && selected) tileFill = DrawUtil.Blend(palette.AccentSoft, palette.Accent, 0.10f);
            using (SolidBrush b = new SolidBrush(tileFill))
            {
                DrawUtil.FillRound(g, b, r, 13f);
            }
            using (Pen pen = new Pen(selected ? palette.Accent : (hover ? DrawUtil.Blend(palette.CardBorder, palette.Accent, 0.45f) : palette.CardBorder),
                                      selected ? 1.8f : 1f))
            {
                DrawUtil.DrawRound(g, pen, r, 13f);
            }

            RectangleF preview = new RectangleF(11f, 10f, Width - 22f, 50f);
            using (GraphicsPath clip = DrawUtil.RoundRect(preview, 9f))
            {
                GraphicsState state = g.Save();
                g.SetClip(clip, CombineMode.Intersect);
                if (barTile)
                {
                    PaintBarPreview(g, preview);
                }
                else
                {
                    PaintThemePreview(g, preview);
                }
                g.Restore(state);
            }

            if (selected)
            {
                // 右上角的小勾选徽标。
                float cx = Width - 14f;
                float cy = 13f;
                using (SolidBrush b = new SolidBrush(palette.Accent))
                {
                    g.FillEllipse(b, cx - 8f, cy - 8f, 16f, 16f);
                }
                using (Pen check = new Pen(palette.AccentText, 1.7f))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    check.LineJoin = LineJoin.Round;
                    g.DrawLines(check, new PointF[]
                    {
                        new PointF(cx - 3.8f, cy + 0.2f),
                        new PointF(cx - 1.0f, cy + 2.8f),
                        new PointF(cx + 4.0f, cy - 2.8f)
                    });
                }
            }

            Rectangle titleRect = new Rectangle(4, 64, Width - 8, 24);
            TextRenderer.DrawText(g, Text ?? string.Empty, Font, titleRect,
                selected ? palette.Accent : palette.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void PaintThemePreview(Graphics g, RectangleF pr)
        {
            ThemePalette tp = ThemePalette.Get(previewTheme);
            using (LinearGradientBrush bg = new LinearGradientBrush(pr, tp.BackgroundTop, tp.BackgroundBottom, LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, pr);
            }
            // 柔和光斑。
            using (SolidBrush blob1 = new SolidBrush(DrawUtil.Alpha(tp.Blob1, tp.IsFrosted ? 190 : 110)))
                g.FillEllipse(blob1, pr.Right - 52f, pr.Y - 24f, 80f, 80f);
            using (SolidBrush blob2 = new SolidBrush(DrawUtil.Alpha(tp.Blob2, tp.IsFrosted ? 170 : 95)))
                g.FillEllipse(blob2, pr.X - 20f, pr.Bottom - 42f, 86f, 62f);
            if (tp.IsFrosted)
            {
                // 磨砂玻璃的斜向反光（不添加颗粒亮点）。
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(42, 255, 255, 255)))
                {
                    PointF[] band = new PointF[]
                    {
                        new PointF(pr.X + pr.Width * 0.52f, pr.Y),
                        new PointF(pr.X + pr.Width * 0.68f, pr.Y),
                        new PointF(pr.X + pr.Width * 0.50f, pr.Bottom),
                        new PointF(pr.X + pr.Width * 0.34f, pr.Bottom)
                    };
                    g.FillPolygon(shine, band);
                }
            }
            // 迷你应用卡片。
            RectangleF card = new RectangleF(pr.X + 16f, pr.Y + 9f, pr.Width - 32f, pr.Height - 18f);
            using (SolidBrush cb = new SolidBrush(tp.CardFill))
            {
                DrawUtil.FillRound(g, cb, card, 7f);
            }
            using (Pen cp = new Pen(tp.CardBorder, 1f))
            {
                DrawUtil.DrawRound(g, cp, card, 7f);
            }
            using (SolidBrush line1 = new SolidBrush(DrawUtil.Alpha(tp.TextPrimary, 180)))
                g.FillRectangle(line1, card.X + 9f, card.Y + 8f, 34f, 4f);
            using (SolidBrush line2 = new SolidBrush(DrawUtil.Alpha(tp.TextMuted, 170)))
                g.FillRectangle(line2, card.X + 9f, card.Y + 15f, 20f, 2.6f);
            // 迷你四色内存条。
            RectangleF miniBar = new RectangleF(card.X + 9f, card.Bottom - 13f, card.Width - 18f, 6.5f);
            BarRenderer.Paint(g, miniBar, 64.0, BarStyle.PastelGradient, tp);
        }

        private void PaintBarPreview(Graphics g, RectangleF pr)
        {
            using (SolidBrush bg = new SolidBrush(palette.FieldFill))
            {
                g.FillRectangle(bg, pr);
            }
            // 淡淡的横向底纹，让预览区域不至于太平。
            using (SolidBrush stripe = new SolidBrush(DrawUtil.Alpha(palette.Accent, 12)))
            {
                g.FillRectangle(stripe, pr.X, pr.Bottom - 14f, pr.Width, 14f);
            }
            RectangleF bar = new RectangleF(pr.X + 12f, pr.Y + (pr.Height - 14f) / 2f - 4f, pr.Width - 24f, 14f);
            BarRenderer.Paint(g, bar, 68.0, previewBarStyle, palette);
            // 小刻度标注，暗示四等分。
            using (SolidBrush dot = new SolidBrush(DrawUtil.Alpha(palette.TextMuted, 120)))
            {
                float baseY = bar.Bottom + 8f;
                for (int i = 0; i < 4; i++)
                {
                    float x = bar.X + bar.Width * (i + 0.5f) / 4f;
                    g.FillRectangle(dot, x - 7f, baseY, 14f, 2f);
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { hover = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }
    }
}
