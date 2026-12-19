// 柔和风格的整数滑块：支持鼠标拖动、点击轨道、滚轮与键盘方向键，坐标按系统 DPI 缩放。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MemOpt
{
    internal enum SoftSliderAccentStyle
    {
        Default = 0,
        // 冰雾风格：填充从主题色过渡到乳白，并带少量细碎亮点，用于磨砂程度调节。
        Frost = 1
    }

    internal sealed class SoftSlider : Control
    {
        private int minimum = 0;
        private int maximum = 100;
        private int value = 0;
        private bool hover;
        private bool dragging;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);
        private SoftSliderAccentStyle accentStyle = SoftSliderAccentStyle.Default;

        public event EventHandler ValueChanged;

        public SoftSlider()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            TabStop = true;
            Cursor = Cursors.Hand;
            Size = new Size(UiScale.S(220f), UiScale.S(28f));
        }

        public int Minimum
        {
            get { return minimum; }
            set
            {
                minimum = value;
                if (maximum < minimum) maximum = minimum;
                Value = value < minimum ? minimum : (value > maximum ? maximum : value);
                Invalidate();
            }
        }

        public int Maximum
        {
            get { return maximum; }
            set
            {
                maximum = value < minimum ? minimum : value;
                if (value > maximum) Value = maximum;
                Invalidate();
            }
        }

        public int Value
        {
            get { return value; }
            set
            {
                if (value < minimum) value = minimum;
                if (value > maximum) value = maximum;
                if (value != this.value)
                {
                    this.value = value;
                    Invalidate();
                    EventHandler handler = ValueChanged;
                    if (handler != null) handler(this, EventArgs.Empty);
                }
            }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        public SoftSliderAccentStyle AccentStyle
        {
            get { return accentStyle; }
            set { accentStyle = value; Invalidate(); }
        }

        private float ThumbRadius
        {
            get { return UiScale.F(8.5f); }
        }

        private float ValueToX(int v)
        {
            float pad = ThumbRadius + UiScale.F(0.5f);
            float left = pad;
            float right = Width - pad;
            if (right <= left || maximum <= minimum) return left;
            float t = (float)(v - minimum) / (maximum - minimum);
            return left + (right - left) * t;
        }

        private void SetValueFromMouse(float x)
        {
            float pad = ThumbRadius + UiScale.F(0.5f);
            float left = pad;
            float right = Width - pad;
            float t = right <= left ? 0f : (x - left) / (right - left);
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            int v = minimum + (int)Math.Round((maximum - minimum) * t);
            Value = v;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            float cy = Height / 2f;
            float ra = ThumbRadius;
            float trackH = 5f * u;
            RectangleF track = new RectangleF(ra + 0.5f * u, cy - trackH / 2f, Math.Max(0f, Width - 2f * (ra + 0.5f * u)), trackH);
            float radius = trackH / 2f;

            if (track.Width > 0f)
            {
                Color trackColor = Enabled ? palette.Track : DrawUtil.Blend(palette.Track, palette.CardFill, 0.35f);
                using (SolidBrush tb = new SolidBrush(trackColor))
                {
                    DrawUtil.FillRound(g, tb, track, radius);
                }
                if (!Enabled)
                {
                    using (Pen border = new Pen(DrawUtil.Alpha(palette.FieldBorder, 170), 1f * u))
                    {
                        DrawUtil.DrawRound(g, border, track, radius);
                    }
                }
            }

            float kx = ValueToX(value);
            float fillWidth = kx - track.X;
            if (fillWidth > 0.5f * u)
            {
                RectangleF fill = new RectangleF(track.X, track.Y, fillWidth, track.Height);
                bool frostAccent = accentStyle == SoftSliderAccentStyle.Frost && Enabled;
                Color from = Enabled ? DrawUtil.Blend(palette.Accent, Color.White, 0.22f) : DrawUtil.Blend(palette.TextMuted, palette.CardFill, 0.3f);
                Color to = Enabled ? palette.Accent : DrawUtil.Blend(palette.TextMuted, palette.CardFill, 0.15f);
                if (frostAccent)
                {
                    from = DrawUtil.Blend(palette.Accent, Color.White, 0.14f);
                    to = DrawUtil.Blend(palette.Accent, Color.White, 0.70f);
                }
                using (LinearGradientBrush fb = new LinearGradientBrush(
                    new RectangleF(track.X, track.Y - 1f, Math.Max(fill.Width, 1f), track.Height + 2f), from, to, 0f))
                {
                    DrawUtil.FillRound(g, fb, fill, radius);
                }
            }

            if (Enabled)
            {
                int haloAlpha = dragging ? 62 : (hover || Focused ? 42 : 26);
                float halo = ra + (dragging ? 5.5f : 4.5f) * u;
                using (SolidBrush hb = new SolidBrush(DrawUtil.Alpha(palette.Accent, haloAlpha)))
                {
                    g.FillEllipse(hb, kx - halo, cy - halo, halo * 2f, halo * 2f);
                }
            }

            float ky = cy - ra;
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(Enabled ? 34 : 16, 0, 0, 0)))
            {
                g.FillEllipse(shadow, kx - ra, ky + 1.2f * u, ra * 2f, ra * 2f);
            }
            Color knobFill = Enabled ? Color.White : Color.FromArgb(222, 227, 235);
            using (SolidBrush kb = new SolidBrush(knobFill))
            {
                g.FillEllipse(kb, kx - ra, ky, ra * 2f, ra * 2f);
            }
            using (Pen kp = new Pen(Enabled ? DrawUtil.Alpha(palette.Accent, (dragging || hover || Focused) ? 235 : 165) : palette.FieldBorder, 1.2f * u))
            {
                g.DrawEllipse(kp, kx - ra, ky, ra * 2f, ra * 2f);
            }

            if (Focused && Enabled)
            {
                float fr = ra + 3.5f * u;
                using (Pen fp = new Pen(DrawUtil.Alpha(palette.Accent, 110), 1f * u))
                {
                    fp.DashStyle = DashStyle.Dot;
                    g.DrawEllipse(fp, kx - fr, cy - fr, fr * 2f, fr * 2f);
                }
            }
        }

        private int Step
        {
            get { return Math.Max(1, (maximum - minimum) / 100); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left) return;
            Focus();
            dragging = true;
            Capture = true;
            SetValueFromMouse(e.X);
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging && Enabled)
            {
                SetValueFromMouse(e.X);
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging && e.Button == MouseButtons.Left)
            {
                dragging = false;
                Capture = false;
                Invalidate();
            }
        }

        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture && dragging)
            {
                dragging = false;
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!Enabled || !Focused) return;
            Value = value + (e.Delta > 0 ? Step : -Step);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled)
            {
                int page = Math.Max(1, (maximum - minimum) / 10);
                if (e.KeyCode == Keys.Left || e.KeyCode == Keys.Down) { Value = value - Step; e.Handled = true; }
                else if (e.KeyCode == Keys.Right || e.KeyCode == Keys.Up) { Value = value + Step; e.Handled = true; }
                else if (e.KeyCode == Keys.PageDown) { Value = value - page; e.Handled = true; }
                else if (e.KeyCode == Keys.PageUp) { Value = value + page; e.Handled = true; }
                else if (e.KeyCode == Keys.Home) { Value = minimum; e.Handled = true; }
                else if (e.KeyCode == Keys.End) { Value = maximum; e.Handled = true; }
            }
            base.OnKeyDown(e);
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { hover = false; Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { dragging = false; Invalidate(); base.OnEnabledChanged(e); }
    }
}
