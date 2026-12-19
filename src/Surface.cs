// 窗体背景、卡片与 Logo 的公共绘制：主界面和设置窗口共用同一套视觉语言。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace MemOpt
{
    internal static class SurfacePainter
    {
        /// <summary>在磨砂玻璃模式下绘制跟随鼠标的轻微高光光晕。</summary>
        public static void DrawPointerGlow(Graphics g, PointF center, float intensity, ThemePalette pal)
        {
            if (!pal.IsFrosted || pal.GlowAlpha <= 0 || intensity <= 0.01f) return;
            if (center.X < -10000f || center.Y < -10000f) return;
            float t = Math.Max(0f, Math.Min(1f, intensity));
            int a1 = (int)Math.Round(pal.GlowAlpha * t);
            int a2 = (int)Math.Round(pal.GlowAlpha * 0.6f * t);
            float radius = pal.GlowRadius > 0.5f ? pal.GlowRadius : UiScale.F(140f);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawGlowEllipse(g, center, radius, pal.GlowColor, a1);
            DrawGlowEllipse(g, center, radius * 0.36f, pal.GlowColor, a2);
        }

        private static void DrawGlowEllipse(Graphics g, PointF center, float radius, Color color, int alpha)
        {
            RectangleF r = new RectangleF(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(r);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterPoint = center;
                    brush.CenterColor = DrawUtil.Alpha(color, alpha);
                    brush.SurroundColors = new Color[] { DrawUtil.Alpha(color, 0) };
                    brush.FocusScales = new PointF(0.10f, 0.10f);
                    g.FillPath(brush, path);
                }
            }
        }

        /// <summary>生成带柔和渐变、光斑与（磨砂材质下的）模糊雾面和玻璃反光的背景位图。</summary>
        public static Bitmap BuildBackdrop(Size size, ThemePalette pal)
        {
            int w = Math.Max(1, size.Width);
            int h = Math.Max(1, size.Height);
            Bitmap bmp = new Bitmap(w, h);
            if (!pal.IsFrosted)
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    DrawBackdropBase(g, w, h, pal);
                }
                return bmp;
            }

            int frost = Math.Max(0, Math.Min(100, pal.FrostLevel));
            // 模糊度：先把背景渲染到较小的画布，再用双三次插值放大回来；磨砂程度越高，画布越小、背景越柔和。
            float softness = 1f + frost * 0.022f; // 1..3.2
            int sw = Math.Max(1, (int)Math.Round(w / softness));
            int sh = Math.Max(1, (int)Math.Round(h / softness));
            using (Bitmap soft = new Bitmap(sw, sh))
            {
                using (Graphics sg = Graphics.FromImage(soft))
                {
                    sg.SmoothingMode = SmoothingMode.AntiAlias;
                    DrawBackdropBase(sg, sw, sh, pal);
                    DrawBokeh(sg, sw, sh, pal, frost);
                }
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;
                    g.DrawImage(soft, new RectangleF(0f, 0f, w, h), new RectangleF(0f, 0f, sw, sh), GraphicsUnit.Pixel);

                    // 雾面：磨砂越强，背景上叠加的乳白色薄雾越明显。
                    if (pal.HazeAlpha > 0)
                    {
                        using (SolidBrush haze = new SolidBrush(Color.FromArgb(pal.HazeAlpha, 255, 255, 255)))
                        {
                            g.FillRectangle(haze, 0, 0, w, h);
                        }
                    }

                    float f = frost / 100f;
                    // 一条非常淡的斜向反光，模拟玻璃表面的漫反射。
                    int shineAlpha = (int)Math.Round(8f + 14f * f);
                    using (LinearGradientBrush shine = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                        Color.FromArgb(shineAlpha, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 70f))
                    {
                        PointF[] band = new PointF[]
                        {
                            new PointF(w * 0.10f, 0f),
                            new PointF(w * 0.30f, 0f),
                            new PointF(w * 0.02f, h),
                            new PointF(-w * 0.18f, h)
                        };
                        g.FillPolygon(shine, band);
                    }
                }
            }
            return bmp;
        }

        private static void DrawBackdropBase(Graphics g, int w, int h, ThemePalette pal)
        {
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                pal.BackgroundTop, pal.BackgroundBottom, 90f))
            {
                g.FillRectangle(bg, 0, 0, w, h);
            }
            DrawBlob(g, new RectangleF(w * 0.50f, -h * 0.20f, w * 0.64f, h * 0.56f), pal.Blob1, pal.BlobAlpha);
            DrawBlob(g, new RectangleF(-w * 0.26f, h * 0.36f, w * 0.68f, h * 0.58f), pal.Blob2, pal.BlobAlpha);
            DrawBlob(g, new RectangleF(w * 0.62f, h * 0.62f, w * 0.58f, h * 0.54f), pal.Blob3, pal.BlobAlpha);
        }

        private static void DrawBokeh(Graphics g, int w, int h, ThemePalette pal, int frost)
        {
            // 磨砂材质下的柔光斑：低模糊度时轮廓较清晰，高模糊度时被柔化融入背景。
            int boost = (int)Math.Round((pal.Theme == UiTheme.Dark ? 26 : 36) * (0.50 + frost * 0.004));
            DrawBlob(g, new RectangleF(w * 0.04f, h * 0.05f, w * 0.24f, w * 0.24f), Color.White, boost);
            DrawBlob(g, new RectangleF(w * 0.72f, h * 0.26f, w * 0.30f, w * 0.30f), Color.White, boost - 8);
            DrawBlob(g, new RectangleF(w * 0.08f, h * 0.64f, w * 0.30f, w * 0.30f), Color.White, boost - 10);
            DrawBlob(g, new RectangleF(w * 0.58f, h * 0.72f, w * 0.28f, w * 0.28f), Color.White, boost - 6);
        }

        private static void DrawBlob(Graphics g, RectangleF r, Color color, int alpha)
        {
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddEllipse(r);
                using (PathGradientBrush brush = new PathGradientBrush(path))
                {
                    brush.CenterColor = DrawUtil.Alpha(color, alpha);
                    brush.SurroundColors = new Color[] { DrawUtil.Alpha(color, 0) };
                    g.FillPath(brush, path);
                }
            }
        }

        /// <summary>绘制带投影、圆角与描边的卡片；alternative 用于稍深一层的次级卡片。radius 为设备像素。</summary>
        public static void DrawCard(Graphics g, RectangleF r, float radius, ThemePalette pal, bool alternative)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            if (pal.CardShadowAlpha > 0)
            {
                using (SolidBrush shadow = new SolidBrush(DrawUtil.Alpha(pal.CardShadow, pal.CardShadowAlpha)))
                {
                    DrawUtil.FillRound(g, shadow, new RectangleF(r.X + 1f * u, r.Y + 4f * u, r.Width - 2f * u, r.Height), radius);
                }
            }
            Color fill;
            if (pal.IsFrosted)
            {
                // 磨砂玻璃卡片使用半透明填充，让背景光斑与鼠标光晕透出一点。
                fill = alternative ? pal.CardGlassAltFill : pal.CardGlassFill;
            }
            else
            {
                fill = alternative ? pal.CardFillAlt : pal.CardFill;
            }
            using (SolidBrush b = new SolidBrush(fill))
            {
                DrawUtil.FillRound(g, b, r, radius);
            }
            if (pal.IsFrosted)
            {
                // 磨砂材质：外侧淡冷色描边 + 内侧柔和高光边，形成玻璃边缘。
                using (Pen outer = new Pen(pal.GlassOuterBorder, 1f * u))
                {
                    DrawUtil.DrawRound(g, outer, new RectangleF(r.X + 0.5f * u, r.Y + 0.5f * u, r.Width - 1f * u, r.Height - 1f * u), radius);
                }
                using (Pen inner = new Pen(pal.GlassInnerBorder, 1.4f * u))
                {
                    DrawUtil.DrawRound(g, inner, new RectangleF(r.X + 1.8f * u, r.Y + 1.8f * u, r.Width - 3.6f * u, r.Height - 3.6f * u), radius - 1.5f * u);
                }
            }
            else
            {
                using (Pen border = new Pen(pal.CardBorder, 1f * u))
                {
                    DrawUtil.DrawRound(g, border, new RectangleF(r.X + 0.5f * u, r.Y + 0.5f * u, r.Width - 1f * u, r.Height - 1f * u), radius);
                }
            }
        }

        private static Bitmap logoTex;
        private static bool logoTried;
        private static readonly object logoSync = new object();

        private static Bitmap LoadLogoTexture()
        {
            lock (logoSync)
            {
                if (!logoTried)
                {
                    logoTried = true;
                    try
                    {
                        using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("MemOpt.memopt-logo.png"))
                        {
                            if (st != null)
                            {
                                using (Image img = Image.FromStream(st))
                                {
                                    logoTex = new Bitmap(img);
                                }
                            }
                        }
                    }
                    catch
                    {
                        logoTex = null;
                    }
                }
                return logoTex;
            }
        }

        /// <summary>绘制主界面 Logo：优先使用嵌入的新 MEM 图标，缺失时用矢量方式兜底。</summary>
        public static void DrawLogo(Graphics g, RectangleF r, ThemePalette pal)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Bitmap tex = LoadLogoTexture();
            if (tex != null)
            {
                InterpolationMode oldInterp = g.InterpolationMode;
                PixelOffsetMode oldPixel = g.PixelOffsetMode;
                CompositingQuality oldComp = g.CompositingQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(tex, r);
                g.InterpolationMode = oldInterp;
                g.PixelOffsetMode = oldPixel;
                g.CompositingQuality = oldComp;
                return;
            }

            float radius = r.Width * 0.225f;
            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(38, 4, 13, 23)))
            {
                DrawUtil.FillRound(g, shadow, new RectangleF(r.X, r.Y + 2f * (r.Height / 40f), r.Width, r.Height), radius);
            }
            using (LinearGradientBrush bg = new LinearGradientBrush(new PointF(r.X, r.Y), new PointF(r.Right, r.Bottom),
                Color.FromArgb(17, 48, 68), Color.FromArgb(4, 13, 23)))
            {
                DrawUtil.FillRound(g, bg, r, radius);
            }
            using (GraphicsPath path = DrawUtil.RoundRect(new RectangleF(r.X + 1f, r.Y + 1f, r.Width - 2f, r.Height - 2f), radius - 1f))
            using (Pen edge = new Pen(Color.FromArgb(90, 120, 200, 200), Math.Max(1f, r.Width * 0.018f)))
            {
                g.DrawPath(edge, path);
            }
            float pt = r.Height * 0.50f * 72f / Math.Max(72f, g.DpiY);
            using (Font fnt = new Font("Segoe UI", pt, FontStyle.Bold, GraphicsUnit.Point))
            using (LinearGradientBrush ink = new LinearGradientBrush(new RectangleF(r.X, r.Y, r.Width, r.Height),
                Color.FromArgb(241, 255, 253), Color.FromArgb(63, 228, 203), 0f))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.DrawString("MEM", fnt, ink, new RectangleF(r.X, r.Y - r.Height * 0.02f, r.Width, r.Height), sf);
            }
        }
    }

    /// <summary>磨砂玻璃下跟随鼠标的高光：记录窗体及所有子控件上的鼠标位置，并平滑移动到目标点。</summary>
    internal sealed class MouseGlow : IDisposable
    {
        private readonly Form form;
        private readonly Timer timer;
        private PointF current;
        private PointF target;
        private float intensity;
        private float targetIntensity;
        private bool hasPoint;
        private bool attached;
        // 每次重绘需要覆盖的半径（设备像素），由窗体根据“光晕大小”设置同步。
        public float Radius = UiScale.F(185f);

        public MouseGlow(Form owner)
        {
            form = owner;
            timer = new Timer();
            timer.Interval = 16;
            timer.Tick += OnTick;
        }

        public PointF Position { get { return current; } }
        public float Intensity { get { return intensity; } }
        public bool HasPoint { get { return hasPoint; } }

        public void Attach(Control root)
        {
            if (attached || root == null) return;
            attached = true;
            Hook(root);
        }

        private void Hook(Control c)
        {
            c.MouseMove += OnMouseMove;
            c.MouseEnter += OnMouseMove;
            c.MouseLeave += OnMouseLeave;
            foreach (Control child in c.Controls) Hook(child);
        }

        private void OnMouseMove(object sender, EventArgs e)
        {
            if (!form.Visible || form.IsDisposed) return;
            target = form.PointToClient(Cursor.Position);
            targetIntensity = 1f;
            if (!hasPoint)
            {
                current = target;
                hasPoint = true;
            }
            if (!timer.Enabled) timer.Start();
        }

        private void OnMouseLeave(object sender, EventArgs e)
        {
            if (!form.Visible || form.IsDisposed) return;
            Point p = form.PointToClient(Cursor.Position);
            if (form.ClientRectangle.Contains(p))
            {
                target = p;
                return;
            }
            targetIntensity = 0f;
            if (!timer.Enabled && intensity > 0.01f) timer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (form.IsDisposed)
            {
                timer.Stop();
                return;
            }
            PointF old = current;
            float oldIntensity = intensity;
            float dx = target.X - current.X;
            float dy = target.Y - current.Y;
            current = new PointF(current.X + dx * 0.32f, current.Y + dy * 0.32f);
            if (Math.Abs(target.X - current.X) + Math.Abs(target.Y - current.Y) < 0.35f) current = target;
            intensity += (targetIntensity - intensity) * 0.20f;
            if (Math.Abs(targetIntensity - intensity) < 0.012f) intensity = targetIntensity;

            if (form.Visible && form.IsHandleCreated)
            {
                float r = Radius;
                float minX = Math.Min(old.X, current.X) - r;
                float minY = Math.Min(old.Y, current.Y) - r;
                float maxX = Math.Max(old.X, current.X) + r;
                float maxY = Math.Max(old.Y, current.Y) + r;
                Rectangle bounds = Rectangle.Round(new RectangleF(minX, minY, maxX - minX, maxY - minY));
                bounds.Intersect(form.ClientRectangle);
                if (bounds.Width > 0 && bounds.Height > 0 && (hasPoint && (oldIntensity > 0.01f || intensity > 0.01f)))
                {
                    form.Invalidate(bounds, true);
                }
            }

            if (current == target && intensity == targetIntensity)
            {
                timer.Stop();
            }
        }

        public void Dispose()
        {
            timer.Stop();
            timer.Dispose();
        }
    }
}
