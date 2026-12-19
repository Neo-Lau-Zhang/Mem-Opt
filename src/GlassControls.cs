// 设置页的新版外观选择卡片与独立开关控件，全部坐标按系统 DPI 缩放。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MemOpt
{
    /// <summary>外观选项卡片：可预览“浅色/深色”主题（含磨砂材质）或三种进度条样式。</summary>
    internal sealed class PreviewTile : Control
    {
        private bool selected;
        private bool hover;
        private bool barMode;
        private bool previewGlass;
        private UiTheme previewTheme = UiTheme.Light;
        private BarStyle previewBarStyle = BarStyle.PastelGradient;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);

        public PreviewTile()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Font = UiDefaults.SmallFont;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(UiScale.S(148f), UiScale.S(96f));
        }

        public bool Selected
        {
            get { return selected; }
            set { if (selected != value) { selected = value; Invalidate(); } }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        public bool BarMode
        {
            get { return barMode; }
            set { barMode = value; Invalidate(); }
        }

        public UiTheme PreviewTheme
        {
            get { return previewTheme; }
            set { previewTheme = value; Invalidate(); }
        }

        public bool PreviewGlass
        {
            get { return previewGlass; }
            set { if (previewGlass != value) { previewGlass = value; Invalidate(); } }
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
            float u = UiScale.Factor;
            RectangleF r = new RectangleF(0.5f * u, 0.5f * u, Width - 1f * u, Height - 1f * u);

            Color tileFill;
            if (palette.IsFrosted)
            {
                tileFill = selected ? DrawUtil.Blend(palette.CardGlassAltFill, palette.Accent, 0.18f)
                                    : (hover ? DrawUtil.Blend(palette.CardGlassAltFill, palette.Accent, 0.07f) : palette.CardGlassAltFill);
            }
            else
            {
                tileFill = selected ? palette.AccentSoft : (hover ? palette.SecondaryHover : palette.CardFillAlt);
            }
            using (SolidBrush b = new SolidBrush(tileFill))
            {
                DrawUtil.FillRound(g, b, r, 13f * u);
            }
            Color borderColor = selected ? palette.Accent
                : (palette.IsFrosted ? palette.GlassOuterBorder : (hover ? DrawUtil.Blend(palette.CardBorder, palette.Accent, 0.45f) : palette.CardBorder));
            using (Pen pen = new Pen(borderColor, (selected ? 1.7f : 1f) * u))
            {
                DrawUtil.DrawRound(g, pen, r, 13f * u);
            }

            float inset = 10f;
            float previewH = Math.Max(UiScale.S(28f), Height - UiScale.S(44f));
            RectangleF preview = new RectangleF(inset * u, 9f * u, Width - 2f * inset * u, previewH);
            using (GraphicsPath clip = DrawUtil.RoundRect(preview, 9f * u))
            {
                GraphicsState state = g.Save();
                g.SetClip(clip, CombineMode.Intersect);
                if (barMode) PaintBarPreview(g, preview, u);
                else PaintThemePreview(g, preview, u);
                g.Restore(state);
            }
            using (Pen pp = new Pen(DrawUtil.Alpha(palette.CardBorder, 150), 1f * u))
            {
                DrawUtil.DrawRound(g, pp, preview, 9f * u);
            }

            if (selected)
            {
                float cx = Width - 15f * u;
                float cy = 15f * u;
                float br = 9f * u;
                using (SolidBrush b = new SolidBrush(palette.Accent))
                {
                    g.FillEllipse(b, cx - br, cy - br, br * 2f, br * 2f);
                }
                using (Pen check = new Pen(palette.AccentText, 1.8f * u))
                {
                    check.StartCap = LineCap.Round;
                    check.EndCap = LineCap.Round;
                    check.LineJoin = LineJoin.Round;
                    g.DrawLines(check, new PointF[]
                    {
                        new PointF(cx - 4.2f * u, cy + 0.2f * u),
                        new PointF(cx - 1.1f * u, cy + 3.1f * u),
                        new PointF(cx + 4.4f * u, cy - 3.1f * u)
                    });
                }
            }

            Rectangle titleRect = new Rectangle(UiScale.S(4f), Height - UiScale.S(32f), Width - UiScale.S(8f), UiScale.S(24f));
            TextRenderer.DrawText(g, Text ?? string.Empty, Font, titleRect,
                selected ? palette.Accent : palette.TextSecondary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        private void PaintThemePreview(Graphics g, RectangleF pr, float u)
        {
            ThemePalette tp = ThemePalette.Get(previewTheme, previewGlass);
            using (LinearGradientBrush bg = new LinearGradientBrush(pr, tp.BackgroundTop, tp.BackgroundBottom, LinearGradientMode.Vertical))
            {
                g.FillRectangle(bg, pr);
            }
            using (SolidBrush blob1 = new SolidBrush(DrawUtil.Alpha(tp.Blob1, tp.IsFrosted ? 185 : 120)))
                g.FillEllipse(blob1, pr.Right - 58f * u, pr.Y - 26f * u, 92f * u, 92f * u);
            using (SolidBrush blob2 = new SolidBrush(DrawUtil.Alpha(tp.Blob2, tp.IsFrosted ? 170 : 110)))
                g.FillEllipse(blob2, pr.X - 26f * u, pr.Bottom - 46f * u, 96f * u, 70f * u);
            if (tp.IsFrosted)
            {
                using (SolidBrush shine = new SolidBrush(Color.FromArgb(34, 255, 255, 255)))
                {
                    PointF[] band = new PointF[]
                    {
                        new PointF(pr.X + pr.Width * 0.56f, pr.Y),
                        new PointF(pr.X + pr.Width * 0.72f, pr.Y),
                        new PointF(pr.X + pr.Width * 0.54f, pr.Bottom),
                        new PointF(pr.X + pr.Width * 0.38f, pr.Bottom)
                    };
                    g.FillPolygon(shine, band);
                }
            }

            // 迷你应用卡片。
            float cw = pr.Width - 34f * u;
            float ch = Math.Min(pr.Height - 14f * u, 44f * u);
            RectangleF card = new RectangleF(pr.X + 17f * u, pr.Y + (pr.Height - ch) / 2f, cw, ch);
            Color cardFill = tp.IsFrosted ? tp.CardGlassFill : tp.CardFill;
            using (SolidBrush cb = new SolidBrush(cardFill))
            {
                DrawUtil.FillRound(g, cb, card, 6f * u);
            }
            using (Pen cp = new Pen(tp.IsFrosted ? tp.GlassInnerBorder : tp.CardBorder, 1f * u))
            {
                DrawUtil.DrawRound(g, cp, card, 6f * u);
            }
            using (SolidBrush line1 = new SolidBrush(DrawUtil.Alpha(tp.TextPrimary, 185)))
                g.FillRectangle(line1, card.X + 8f * u, card.Y + 6f * u, 32f * u, 3.2f * u);
            using (SolidBrush line2 = new SolidBrush(DrawUtil.Alpha(tp.TextMuted, 170)))
                g.FillRectangle(line2, card.X + 8f * u, card.Y + 12f * u, 18f * u, 2.2f * u);
            RectangleF miniBar = new RectangleF(card.X + 8f * u, card.Bottom - Math.Max(11f * u, card.Height * 0.26f), card.Width - 16f * u, Math.Max(5f * u, 6.5f * u));
            // 迷你进度条：直接按比例绘制，不再次应用 DPI 缩放。
            using (SolidBrush tb = new SolidBrush(tp.Track))
            {
                DrawUtil.FillRound(g, tb, miniBar, miniBar.Height / 2f);
            }
            float miniFillW = miniBar.Width * 0.68f;
            using (GraphicsPath clip = DrawUtil.RoundRect(miniBar, miniBar.Height / 2f))
            {
                GraphicsState st = g.Save();
                g.SetClip(clip, CombineMode.Intersect);
                using (LinearGradientBrush lb = new LinearGradientBrush(new PointF(miniBar.X, miniBar.Y), new PointF(miniBar.X + miniFillW, miniBar.Y),
                    tp.BarPastel[0], tp.BarPastel[3]))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Positions = new float[] { 0f, 0.16f, 0.34f, 0.41f, 0.59f, 0.66f, 0.84f, 1f };
                    blend.Colors = new Color[] { tp.BarPastel[0], tp.BarPastel[0], tp.BarPastel[1], tp.BarPastel[1], tp.BarPastel[2], tp.BarPastel[2], tp.BarPastel[3], tp.BarPastel[3] };
                    lb.InterpolationColors = blend;
                    g.FillRectangle(lb, new RectangleF(miniBar.X, miniBar.Y, miniFillW, miniBar.Height));
                }
                g.Restore(st);
            }
        }

        private void PaintBarPreview(Graphics g, RectangleF pr, float u)
        {
            using (SolidBrush bg = new SolidBrush(palette.FieldFill))
            {
                g.FillRectangle(bg, pr);
            }
            using (SolidBrush stripe = new SolidBrush(DrawUtil.Alpha(palette.Accent, 14)))
            {
                g.FillRectangle(stripe, pr.X, pr.Bottom - 15f * u, pr.Width, 15f * u);
            }
            RectangleF bar = new RectangleF(pr.X + 12f * u, pr.Y + (pr.Height - 14f * u) / 2f - 4f * u, pr.Width - 24f * u, 14f * u);
            BarRenderer.Paint(g, bar, 68.0, previewBarStyle, palette);
            using (SolidBrush dot = new SolidBrush(DrawUtil.Alpha(palette.TextMuted, 120)))
            {
                float baseY = bar.Bottom + 8f * u;
                for (int i = 0; i < 4; i++)
                {
                    float x = bar.X + bar.Width * (i + 0.5f) / 4f;
                    g.FillRectangle(dot, x - 7f * u, baseY, 14f * u, 2f * u);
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

    /// <summary>胶囊形开关：用于独立控制磨砂玻璃材质。</summary>
    internal sealed class PillSwitch : Control
    {
        private bool isChecked;
        private bool hover;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);

        public event EventHandler CheckedChanged;

        public PillSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(UiScale.S(46f), UiScale.S(26f));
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
            RectangleF r = new RectangleF(0.5f * u, 0.5f * u, Width - 1f * u, Height - 1f * u);
            float radius = r.Height / 2f;

            Color track;
            if (!Enabled) track = palette.Track;
            else if (isChecked) track = hover ? DrawUtil.Blend(palette.Accent, Color.White, 0.10f) : palette.Accent;
            else track = hover ? DrawUtil.Blend(palette.Track, palette.Accent, 0.25f) : palette.Track;
            using (SolidBrush tb = new SolidBrush(track))
            {
                DrawUtil.FillRound(g, tb, r, radius);
            }
            if (!isChecked)
            {
                using (Pen bp = new Pen(palette.FieldBorder, 1f * u))
                {
                    DrawUtil.DrawRound(g, bp, r, radius);
                }
            }

            float pad = 3.2f * u;
            float knob = r.Height - pad * 2f;
            float kx = isChecked ? r.Right - pad - knob : r.X + pad;
            RectangleF kr = new RectangleF(kx, r.Y + pad, knob, knob);
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(45, 0, 0, 0)))
            {
                g.FillEllipse(shadow, kr.X, kr.Y + 1.2f * u, kr.Width, kr.Height);
            }
            using (SolidBrush kb = new SolidBrush(Enabled ? Color.White : Color.FromArgb(220, 225, 232)))
            {
                g.FillEllipse(kb, kr);
            }

            if (Focused && Enabled)
            {
                using (Pen fp = new Pen(DrawUtil.Alpha(palette.Accent, 160), 1.2f * u))
                {
                    fp.DashStyle = DashStyle.Dot;
                    DrawUtil.DrawRound(g, fp, new RectangleF(r.X - 2f * u, r.Y - 2f * u, r.Width + 4f * u, r.Height + 4f * u), radius + 2f * u);
                }
            }
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { hover = false; Invalidate(); base.OnLostFocus(e); }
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
    }
}
