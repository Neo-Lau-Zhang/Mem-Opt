// 磨砂程度实时预览：只在一小块样张里演示模糊、雾面与玻璃光泽的变化，
// 拖动滑块时不会改动真实窗口外观，点击“应用”后才应用到界面。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace MemOpt
{
    internal sealed class FrostPreview : Control
    {
        private const string FontName = "Microsoft YaHei UI";
        private int frostLevel = 45;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);
        private Bitmap scene;
        private Size sceneSize;
        private UiTheme sceneTheme = UiTheme.Light;
        private bool sceneGlass;

        public FrostPreview()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            TabStop = false;
            AccessibleName = "磨砂效果预览";
            AccessibleDescription = "展示当前磨砂程度对应的模糊、雾面与玻璃光泽效果";
        }

        public int FrostLevel
        {
            get { return frostLevel; }
            set
            {
                int v = value < 0 ? 0 : (value > 100 ? 100 : value);
                if (v == frostLevel) return;
                frostLevel = v;
                Invalidate();
            }
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set
            {
                if (value == null) return;
                palette = value;
                Invalidate();
            }
        }

        private static Color C(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        private static string LevelName(int frost)
        {
            if (frost <= 10) return Loc.T("清透");
            if (frost <= 42) return Loc.T("轻柔");
            if (frost <= 75) return Loc.T("柔雾");
            return Loc.T("浓雾");
        }

        private void EnsureScene()
        {
            if (scene != null && sceneSize == ClientSize && sceneTheme == palette.Theme && sceneGlass == palette.IsFrosted) return;
            if (scene != null)
            {
                scene.Dispose();
                scene = null;
            }
            sceneSize = ClientSize;
            sceneTheme = palette.Theme;
            sceneGlass = palette.IsFrosted;
            if (Width < 4 || Height < 4) return;
            scene = BuildScene(Width, Height, palette.Theme);
        }

        private static void DrawDot(Graphics g, float cx, float cy, float diameter, Color color, int alpha)
        {
            using (SolidBrush b = new SolidBrush(DrawUtil.Alpha(color, alpha)))
            {
                g.FillEllipse(b, cx - diameter / 2f, cy - diameter / 2f, diameter, diameter);
            }
        }

        // 样张底图：一块色彩清新的小景（天空、圆片、山丘），模糊后变化更直观。
        private static Bitmap BuildScene(int w, int h, UiTheme theme)
        {
            Bitmap bmp = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                bool dark = theme == UiTheme.Dark;
                Color top = dark ? C(0x1E2A4C) : C(0xFFE4D4);
                Color mid = dark ? C(0x342C62) : C(0xDDE7FF);
                Color bottom = dark ? C(0x154952) : C(0xD4F2EB);
                using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), top, bottom, 90f))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Positions = new float[] { 0f, 0.55f, 1f };
                    blend.Colors = new Color[] { top, mid, bottom };
                    bg.InterpolationColors = blend;
                    g.FillRectangle(bg, 0, 0, w, h);
                }

                Color[] dots = dark
                    ? new Color[] { C(0x7CA8FF), C(0xFFD27A), C(0xFFAE8A), C(0x9A8CFF), C(0x6FE3C9) }
                    : new Color[] { C(0xFFB6A6), C(0xFFE08F), C(0xA8C8FF), C(0xE0B8F2), C(0x9FE8D2) };
                float dh = h * 0.46f;
                DrawDot(g, w * 0.38f, h * 0.32f, dh, dots[1], 235);
                DrawDot(g, w * 0.53f, h * 0.22f, h * 0.38f, dots[0], 225);
                DrawDot(g, w * 0.66f, h * 0.62f, h * 0.48f, dots[2], 220);
                DrawDot(g, w * 0.79f, h * 0.30f, h * 0.36f, dots[3], 215);
                DrawDot(g, w * 0.90f, h * 0.68f, h * 0.44f, dots[4], 220);
                DrawDot(g, w * 0.48f, h * 0.78f, h * 0.30f, dark ? C(0xFFC36B) : C(0xFFC489), 210);

                using (GraphicsPath hill = new GraphicsPath())
                {
                    hill.AddBezier(0f, h * 0.80f, w * 0.20f, h * 0.50f, w * 0.36f, h * 0.66f, w * 0.58f, h * 0.90f);
                    hill.AddLine(w * 0.58f, h, 0f, h);
                    hill.CloseFigure();
                    using (SolidBrush b = new SolidBrush(DrawUtil.Alpha(dark ? C(0x2F9A96) : C(0x8FDCC4), 210)))
                    {
                        g.FillPath(b, hill);
                    }
                }
                using (GraphicsPath hill2 = new GraphicsPath())
                {
                    hill2.AddBezier(w * 0.40f, h, w * 0.58f, h * 0.58f, w * 0.78f, h * 0.84f, w, h * 0.52f);
                    hill2.AddLine(w, h, w * 0.40f, h);
                    hill2.CloseFigure();
                    using (SolidBrush b = new SolidBrush(DrawUtil.Alpha(dark ? C(0x5673E0) : C(0xAAB4F5), 215)))
                    {
                        g.FillPath(b, hill2);
                    }
                }

            }
            return bmp;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            if (Width < 8 || Height < 8) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            float u = UiScale.Factor;
            RectangleF full = new RectangleF(0.5f * u, 0.5f * u, Width - 1f * u, Height - 1f * u);
            float radius = UiScale.F(14f);
            EnsureScene();
            if (scene == null) return;

            int frost = Math.Max(0, Math.Min(100, frostLevel));
            bool dark = palette.Theme == UiTheme.Dark;

            using (GraphicsPath clip = DrawUtil.RoundRect(full, radius))
            {
                GraphicsState state = g.Save();
                g.SetClip(clip, CombineMode.Intersect);

                // 用降采样再双三次放大的方式示意模糊：磨砂程度越高，采样越小、画面越柔。
                float softness = 1f + frost * 0.04f;
                int sw = Math.Max(2, (int)Math.Round(Width / softness));
                int sh = Math.Max(1, (int)Math.Round(Height / softness));
                using (Bitmap soft = new Bitmap(sw, sh))
                {
                    using (Graphics sg = Graphics.FromImage(soft))
                    {
                        sg.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        sg.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        sg.CompositingQuality = CompositingQuality.HighQuality;
                        sg.DrawImage(scene, new Rectangle(0, 0, sw, sh));
                    }
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.DrawImage(soft, new RectangleF(0f, 0f, Width, Height));
                }

                float f = frost / 100f;
                int haze = (int)Math.Round((dark ? 26f : 56f) * f);
                using (SolidBrush hb = new SolidBrush(Color.FromArgb(haze, 255, 255, 255)))
                {
                    g.FillRectangle(hb, 0, 0, Width, Height);
                }

                // 只保留玻璃表面的斜向反光，不再叠加任何颗粒噪声。
                using (LinearGradientBrush shine = new LinearGradientBrush(new Rectangle(0, 0, Width, Height),
                    Color.FromArgb((int)Math.Round(12f + 20f * f), 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 68f))
                {
                    PointF[] band = new PointF[]
                    {
                        new PointF(Width * 0.26f, 0f),
                        new PointF(Width * 0.42f, 0f),
                        new PointF(Width * 0.22f, Height),
                        new PointF(Width * 0.06f, Height)
                    };
                    g.FillPolygon(shine, band);
                }

                float pad = UiScale.F(12f);
                if (!Enabled)
                {
                    using (SolidBrush dim = new SolidBrush(DrawUtil.Alpha(palette.CardFill, 140)))
                    {
                        g.FillRectangle(dim, 0, 0, Width, Height);
                    }
                }

                // 左侧迷你玻璃卡片，展示半透明卡片叠在模糊背景上的观感。
                RectangleF card = new RectangleF(pad, UiScale.F(8f), UiScale.F(132f), Height - UiScale.F(16f));
                Color cardFill = dark ? Color.FromArgb(92, 18, 28, 48) : Color.FromArgb(150, 255, 255, 255);
                using (SolidBrush cb = new SolidBrush(cardFill))
                {
                    DrawUtil.FillRound(g, cb, card, UiScale.F(9f));
                }
                using (Pen cp = new Pen(Color.FromArgb(115, 255, 255, 255), 1f * u))
                {
                    DrawUtil.DrawRound(g, cp, card, UiScale.F(9f));
                }
                Color ink = dark ? Color.FromArgb(242, 247, 252) : Color.FromArgb(238, 32, 46, 72);
                using (Font fnt = new Font(FontName, 7.5F, FontStyle.Bold, GraphicsUnit.Point))
                using (SolidBrush inkBrush = new SolidBrush(ink))
                {
                    g.DrawString("MemOpt", fnt, inkBrush, card.X + UiScale.F(10f), card.Y + UiScale.F(4.5f));
                }
                float barX = card.X + UiScale.F(10f);
                float barY = card.Bottom - UiScale.F(13f);
                float barW = card.Width - UiScale.F(20f);
                float barH = UiScale.F(4.5f);
                float gap = UiScale.F(2f);
                float segW = (barW - gap * 3f) / 4f;
                for (int i = 0; i < 4; i++)
                {
                    using (SolidBrush sb = new SolidBrush(Color.FromArgb(235, palette.BarPastel[i])))
                    {
                        DrawUtil.FillRound(g, sb, new RectangleF(barX + i * (segW + gap), barY, segW, barH), barH / 2f);
                    }
                }

                // 右侧等级徽标：清透 / 轻柔 / 柔雾 / 浓雾 + 当前数值。
                string levelText = Enabled
                    ? LevelName(frost) + "  " + frost.ToString(CultureInfo.InvariantCulture) + "%"
                    : Loc.T("磨砂已关闭");
                using (Font lf = new Font(FontName, 8F, FontStyle.Bold, GraphicsUnit.Point))
                {
                    SizeF sz = g.MeasureString(levelText, lf);
                    float chipW = Math.Min(sz.Width + UiScale.F(22f), full.Width - card.Width - pad * 3f);
                    float chipH = UiScale.F(24f);
                    RectangleF chip = new RectangleF(full.Right - pad - chipW, (Height - chipH) / 2f, chipW, chipH);
                    Color chipFill = dark ? Color.FromArgb(120, 12, 22, 40) : Color.FromArgb(138, 255, 255, 255);
                    using (SolidBrush cb = new SolidBrush(chipFill))
                    {
                        DrawUtil.FillRound(g, cb, chip, chipH / 2f);
                    }
                    using (Pen cp = new Pen(Color.FromArgb(105, 255, 255, 255), 1f * u))
                    {
                        DrawUtil.DrawRound(g, cp, chip, chipH / 2f);
                    }
                    Color chipInk = Enabled
                        ? (dark ? Color.FromArgb(238, 245, 252) : Color.FromArgb(235, 40, 58, 88))
                        : palette.TextMuted;
                    using (SolidBrush tb = new SolidBrush(chipInk))
                    using (StringFormat sf = new StringFormat())
                    {
                        sf.Alignment = StringAlignment.Center;
                        sf.LineAlignment = StringAlignment.Center;
                        sf.FormatFlags = StringFormatFlags.NoWrap;
                        sf.Trimming = StringTrimming.EllipsisCharacter;
                        g.DrawString(levelText, lf, tb, chip, sf);
                    }
                }

                g.Restore(state);
            }

            using (Pen outer = new Pen(palette.IsFrosted ? DrawUtil.Alpha(palette.GlassOuterBorder, 130) : DrawUtil.Alpha(palette.CardBorder, 200), 1f * u))
            {
                DrawUtil.DrawRound(g, outer, full, radius);
            }
            using (Pen inner = new Pen(Color.FromArgb(dark ? 34 : 105, 255, 255, 255), 1.2f * u))
            {
                DrawUtil.DrawRound(g, inner, new RectangleF(full.X + 1.6f * u, full.Y + 1.6f * u, full.Width - 3.2f * u, full.Height - 3.2f * u), radius - 1.5f * u);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && scene != null)
            {
                scene.Dispose();
                scene = null;
            }
            base.Dispose(disposing);
        }
    }
}
