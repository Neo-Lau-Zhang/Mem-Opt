// 界面主题、调色板、DPI 缩放与通用绘图工具。
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MemOpt.Shared;

namespace MemOpt
{
    // 颜色主题只有浅色与深色；磨砂玻璃是独立的开关，可以和任意一种主题组合。
    internal enum UiTheme
    {
        Light = 0,
        Dark = 1
    }

    // 内存进度条外观：柔和四段渐变（默认）、四段纯色、经典单色。
    internal enum BarStyle
    {
        PastelGradient = 0,
        PastelSolid = 1,
        Classic = 2
    }

    /// <summary>按系统 DPI 对 96 DPI 下的逻辑像素做等比缩放，保证高缩放比例下文字清晰不模糊。</summary>
    internal static class UiScale
    {
        public static readonly float Factor = Detect();

        private static float Detect()
        {
            try
            {
                // 仅用于自动化预览：允许用环境变量强制指定缩放比例。
                string forced = Environment.GetEnvironmentVariable("MEMOPT_UI_SCALE");
                float f;
                if (!string.IsNullOrEmpty(forced) &&
                    float.TryParse(forced, NumberStyles.Float, CultureInfo.InvariantCulture, out f) && f >= 1f && f <= 3f)
                {
                    return f;
                }
            }
            catch { }
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    float dpi = g.DpiX;
                    if (dpi >= 96f) return dpi / 96f;
                }
            }
            catch { }
            return 1f;
        }

        public static int S(int value) { return (int)Math.Round(value * Factor); }
        public static int S(float value) { return (int)Math.Round(value * Factor); }
        public static float F(float value) { return value * Factor; }
        public static Rectangle Rect(int x, int y, int w, int h) { return new Rectangle(S(x), S(y), S(w), S(h)); }
        public static RectangleF RectF(float x, float y, float w, float h) { return new RectangleF(F(x), F(y), F(w), F(h)); }
    }

    /// <summary>Windows 标题栏深色适配：深色主题下把原生标题栏也变成深色。</summary>
    internal static class NativeTheme
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        public static void ApplyTitleBar(IntPtr handle, UiTheme theme)
        {
            if (handle == IntPtr.Zero) return;
            int dark = theme == UiTheme.Dark ? 1 : 0;
            try
            {
                // Win10 2004+ 属性号为 20，更早版本为 19。
                int hr = DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
                if (hr != 0) DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int));
            }
            catch { }
        }
    }

    /// <summary>一套主题对应的所有颜色。浅色/深色各自拥有普通版与磨砂版，共四套。</summary>
    internal sealed class ThemePalette
    {
        public UiTheme Theme;
        public Color BackgroundTop;
        public Color BackgroundBottom;
        public Color Blob1;
        public Color Blob2;
        public Color Blob3;
        public int BlobAlpha;

        public Color CardFill;
        public Color CardFillAlt;
        public Color CardBorder;
        public Color CardShadow;
        public int CardShadowAlpha;
        public Color Divider;

        public Color TextPrimary;
        public Color TextSecondary;
        public Color TextMuted;

        public Color Accent;
        public Color AccentDark;
        public Color AccentText;
        public Color AccentSoft;

        public Color SecondaryFill;
        public Color SecondaryHover;
        public Color SecondaryBorder;
        public Color GhostHover;

        public Color FieldFill;
        public Color FieldBorder;
        public Color Track;

        public Color StatusCalmBg;
        public Color StatusCalmText;
        public Color StatusWarnBg;
        public Color StatusWarnText;
        public Color StatusDangerBg;
        public Color StatusDangerText;

        public Color[] BarPastel;
        public Color BarOutline;
        public Color BarSeparator;

        // 磨砂玻璃相关：半透明卡片填充、玻璃描边、鼠标跟随光晕与窗口整体透明度。
        public Color CardGlassFill;
        public Color CardGlassAltFill;
        public Color GlassOuterBorder;
        public Color GlassInnerBorder;
        public Color GlowColor;
        public int GlowAlpha;
        // 光晕半径（设备像素），由“光晕大小”百分比换算得到。
        public float GlowRadius;
        public float WindowOpacity;
        public bool IsFrosted;
        // 磨砂程度 0..100 与背景雾面叠加的白色透明度。
        public int FrostLevel;
        public int HazeAlpha;

        private static readonly ThemePalette LightPalette = BuildLight();
        private static readonly ThemePalette DarkPalette = BuildDark();
        private static readonly ThemePalette LightGlassPalette = BuildGlassLight(LightPalette);
        private static readonly ThemePalette DarkGlassPalette = BuildGlassDark(DarkPalette);
        private static readonly ThemePalette HighContrastPalette = BuildHighContrast();

        public static ThemePalette Get(UiTheme theme, bool glass)
        {
            if (theme == UiTheme.Dark) return glass ? DarkGlassPalette : DarkPalette;
            return glass ? LightGlassPalette : LightPalette;
        }

        public static ThemePalette Get(UiTheme theme)
        {
            return Get(theme, false);
        }

        /// <summary>根据当前配置生成调色板：在基础主题之上应用透明度、磨砂程度、光晕大小与强度。</summary>
        public static ThemePalette ForSettings(Settings s)
        {
            // 高对比度模式：纯黑底、白字、黄色强调，不启用磨砂、透明或光晕。
            if (s.FollowHighContrast && SystemInformation.HighContrast)
            {
                ThemePalette hc = HighContrastPalette.CopyForSettings();
                hc.IsFrosted = false;
                hc.WindowOpacity = 1f;
                hc.GlowAlpha = 0;
                hc.GlowRadius = 0f;
                hc.FrostLevel = 0;
                hc.HazeAlpha = 0;
                return hc;
            }
            ThemePalette p = Get(s.Theme, s.GlassEnabled).CopyForSettings();
            if (!p.IsFrosted)
            {
                p.WindowOpacity = 1f;
                p.GlowAlpha = 0;
                p.GlowRadius = 0f;
                p.FrostLevel = 0;
                p.HazeAlpha = 0;
                return p;
            }
            int transparency = ClampInt(s.TransparencyPercent, 0, 30);
            int frost = ClampInt(s.FrostLevel, 0, 100);
            int size = ClampInt(s.GlowSizePercent, 20, 200);
            int strength = ClampInt(s.GlowStrengthPercent, 0, 200);

            p.WindowOpacity = 1f - transparency / 100f;
            // 低磨砂区间额外降低不透明度，让“磨砂程度 0”时能真正看清窗口背后的内容；
            // 在 35 及以上保持原来的透明度语义（仅由透明度滑块决定）。
            if (transparency > 0 && frost < 35)
            {
                float t = (35f - frost) / 35f;
                float clarity = 0.50f * t * t;
                p.WindowOpacity = Math.Max(0.35f, p.WindowOpacity - clarity);
            }
            p.FrostLevel = frost;
            // 磨砂越强，背景雾面与卡片乳白感越明显；整体调轻，避免 0 时仍看不透背景。
            p.HazeAlpha = (int)Math.Round((p.Theme == UiTheme.Dark ? 12 : 24) * (frost / 100.0));
            int delta = (int)Math.Round((frost - 45) * 0.42);
            p.CardGlassFill = WithAlpha(p.CardGlassFill, ClampInt(p.CardGlassFill.A + delta, 110, 236));
            p.CardGlassAltFill = WithAlpha(p.CardGlassAltFill, ClampInt(p.CardGlassAltFill.A + delta, 100, 228));
            p.GlowRadius = UiScale.F(140f * size / 100f);
            p.GlowAlpha = (int)Math.Round(p.GlowAlpha * strength / 100.0);
            return p;
        }

        /// <summary>复制整份调色板（包含磨砂玻璃相关字段），供滑块调校时生成独立副本。</summary>
        private ThemePalette CopyForSettings()
        {
            ThemePalette p = (ThemePalette)MemberwiseClone();
            p.BarPastel = (Color[])BarPastel.Clone();
            return p;
        }

        /// <summary>返回叠加了节日配色的独立调色板；None 返回原调色板。</summary>
        public ThemePalette WithFestival(FestivalKind kind)
        {
            if (kind == FestivalKind.None) return this;
            ThemePalette p = CopyForSettings();
            bool dark = p.Theme == UiTheme.Dark;
            switch (kind)
            {
                case FestivalKind.SpringFestival:
                    if (dark)
                    {
                        p.BackgroundTop = C(0x241818); p.BackgroundBottom = C(0x1A1214);
                        p.Blob1 = C(0x6B2C2B); p.Blob2 = C(0x5B3A24); p.Blob3 = C(0x4B2020);
                        p.CardFill = C(0x2F2325); p.CardFillAlt = C(0x332A2A);
                        p.CardBorder = C(0x5A4547);
                        p.BarPastel = new Color[] { C(0xE88F86), C(0xEFB27D), C(0xF4D180), C(0xE9B0C0) };
                    }
                    else
                    {
                        p.BackgroundTop = C(0xFFF5EE); p.BackgroundBottom = C(0xFFE8E4);
                        p.Blob1 = C(0xFFD6AE); p.Blob2 = C(0xFFB4AE); p.Blob3 = C(0xFFE08A);
                        p.CardFill = C(0xFFFDF8); p.CardFillAlt = C(0xFFF4EA);
                        p.Accent = C(0xE2574C); p.AccentDark = C(0xC8433A); p.AccentText = Color.White;
                        p.AccentSoft = C(0xFCE3DD);
                        p.BarPastel = new Color[] { C(0xF0998F), C(0xF2B37E), C(0xF6D27A), C(0xF7B7C4) };
                    }
                    break;
                case FestivalKind.Halloween:
                    if (dark)
                    {
                        p.BackgroundTop = C(0x1E1526); p.BackgroundBottom = C(0x151020);
                        p.Blob1 = C(0x5A2E1F); p.Blob2 = C(0x3C2A5E); p.Blob3 = C(0x4A2352);
                        p.CardFill = C(0x2A2034); p.CardFillAlt = C(0x2E2439);
                        p.CardBorder = C(0x52405F);
                        p.BarPastel = new Color[] { C(0xF2A44E), C(0xB899E0), C(0xF4C66A), C(0xF2B8D8) };
                    }
                    else
                    {
                        p.BackgroundTop = C(0xFFF5EB); p.BackgroundBottom = C(0xF2E9F8);
                        p.Blob1 = C(0xFFC98E); p.Blob2 = C(0xD6B5F0); p.Blob3 = C(0xFFB36B);
                        p.CardFill = C(0xFFFCF9); p.CardFillAlt = C(0xFBF3FA);
                        p.Accent = C(0xE27D22); p.AccentDark = C(0xC96712); p.AccentText = Color.White;
                        p.AccentSoft = C(0xFBE6D2);
                        p.BarPastel = new Color[] { C(0xF2A44E), C(0xB899E0), C(0xF4C66A), C(0xF2B8D8) };
                    }
                    break;
                case FestivalKind.Christmas:
                    if (dark)
                    {
                        p.BackgroundTop = C(0x16201F); p.BackgroundBottom = C(0x111817);
                        p.Blob1 = C(0x3E2528); p.Blob2 = C(0x1E3E31); p.Blob3 = C(0x3A3120);
                        p.CardFill = C(0x222C2C); p.CardFillAlt = C(0x263232);
                        p.CardBorder = C(0x3D5550);
                        p.BarPastel = new Color[] { C(0xE88888), C(0x8CCCA8), C(0xF1D691), C(0xE7B4A8) };
                    }
                    else
                    {
                        p.BackgroundTop = C(0xFFF3F1); p.BackgroundBottom = C(0xEEF7F1);
                        p.Blob1 = C(0xF5B7B7); p.Blob2 = C(0xB5DCC4); p.Blob3 = C(0xF6D58F);
                        p.CardFill = C(0xFFFDFD); p.CardFillAlt = C(0xF8FAF8);
                        p.Accent = C(0xD34B4B); p.AccentDark = C(0xB83C3C); p.AccentText = Color.White;
                        p.AccentSoft = C(0xF8DCDC);
                        p.BarPastel = new Color[] { C(0xE88888), C(0x8CCCA8), C(0xF1D691), C(0xE7B4A8) };
                    }
                    break;
                case FestivalKind.NationalDay:
                    if (dark)
                    {
                        p.BackgroundTop = C(0x24181A); p.BackgroundBottom = C(0x1A1012);
                        p.Blob1 = C(0x5A2525); p.Blob2 = C(0x5A3520); p.Blob3 = C(0x40222A);
                        p.CardFill = C(0x2E2224); p.CardFillAlt = C(0x31282A);
                        p.CardBorder = C(0x5C4548);
                        p.BarPastel = new Color[] { C(0xE98888), C(0xF0B07A), C(0xF2D17A), C(0xE9A0B4) };
                    }
                    else
                    {
                        p.BackgroundTop = C(0xFFF3EC); p.BackgroundBottom = C(0xFFE8E1);
                        p.Blob1 = C(0xF6C1AC); p.Blob2 = C(0xF2A4A4); p.Blob3 = C(0xF8D88C);
                        p.CardFill = C(0xFFFDF9); p.CardFillAlt = C(0xFFF5EE);
                        p.Accent = C(0xDF3E3E); p.AccentDark = C(0xC63131); p.AccentText = Color.White;
                        p.AccentSoft = C(0xF9DAD8);
                        p.BarPastel = new Color[] { C(0xE98888), C(0xF0B07A), C(0xF2D17A), C(0xE9A0B4) };
                    }
                    break;
                case FestivalKind.MidAutumn:
                    if (dark)
                    {
                        p.BackgroundTop = C(0x151B33); p.BackgroundBottom = C(0x0E1324);
                        p.Blob1 = C(0x343C69); p.Blob2 = C(0x1C3A4A); p.Blob3 = C(0x4A412A);
                        p.CardFill = C(0x1E253D); p.CardFillAlt = C(0x242C46);
                        p.CardBorder = C(0x3E4A70);
                        p.BarPastel = new Color[] { C(0xE6C783), C(0xA9C4E8), C(0xF2D49A), C(0xD7C3E6) };
                    }
                    else
                    {
                        p.BackgroundTop = C(0xFAF5EC); p.BackgroundBottom = C(0xEEF2FA);
                        p.Blob1 = C(0xEBD7AE); p.Blob2 = C(0xC9D8F2); p.Blob3 = C(0xE6D9F4);
                        p.CardFill = C(0xFFFDFA); p.CardFillAlt = C(0xF4F6FC);
                        p.BarPastel = new Color[] { C(0xE6C783), C(0xA9C4E8), C(0xF2D49A), C(0xD7C3E6) };
                    }
                    break;
                case FestivalKind.AprilFools:
                    if (dark)
                    {
                        p.BackgroundTop = C(0x201B2A); p.BackgroundBottom = C(0x171723);
                        p.Blob1 = C(0x4A2256); p.Blob2 = C(0x1E4A45); p.Blob3 = C(0x4B3E1E);
                        p.CardFill = C(0x292334); p.CardFillAlt = C(0x2B2A3E);
                        p.CardBorder = C(0x4D4364);
                        p.BarPastel = new Color[] { C(0xF09AD2), C(0x8EDDC7), C(0xF4D56E), C(0xE8A7EF) };
                    }
                    else
                    {
                        p.BackgroundTop = C(0xFDF4FB); p.BackgroundBottom = C(0xEEF9F5);
                        p.Blob1 = C(0xF7B8DE); p.Blob2 = C(0xAEE8D8); p.Blob3 = C(0xF7E08A);
                        p.CardFill = C(0xFFFDFF); p.CardFillAlt = C(0xF3FBF9);
                        p.Accent = C(0xC247B0); p.AccentDark = C(0xA23895); p.AccentText = Color.White;
                        p.AccentSoft = C(0xF6DDF3);
                        p.BarPastel = new Color[] { C(0xF09AD2), C(0x8EDDC7), C(0xF4D56E), C(0xE8A7EF) };
                    }
                    break;
            }
            p.CardGlassFill = WithAlpha(p.CardFill, p.CardGlassFill.A);
            p.CardGlassAltFill = WithAlpha(p.CardFillAlt, p.CardGlassAltFill.A);
            return p;
        }

        private static int ClampInt(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        private static Color WithAlpha(Color c, int alpha)
        {
            return Color.FromArgb(ClampInt(alpha, 0, 255), c.R, c.G, c.B);
        }

        private static Color C(int rgb)
        {
            return Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF);
        }

        private static ThemePalette Clone(ThemePalette src)
        {
            ThemePalette p = new ThemePalette();
            p.Theme = src.Theme;
            p.BackgroundTop = src.BackgroundTop;
            p.BackgroundBottom = src.BackgroundBottom;
            p.Blob1 = src.Blob1;
            p.Blob2 = src.Blob2;
            p.Blob3 = src.Blob3;
            p.BlobAlpha = src.BlobAlpha;
            p.CardFill = src.CardFill;
            p.CardFillAlt = src.CardFillAlt;
            p.CardBorder = src.CardBorder;
            p.CardShadow = src.CardShadow;
            p.CardShadowAlpha = src.CardShadowAlpha;
            p.Divider = src.Divider;
            p.TextPrimary = src.TextPrimary;
            p.TextSecondary = src.TextSecondary;
            p.TextMuted = src.TextMuted;
            p.Accent = src.Accent;
            p.AccentDark = src.AccentDark;
            p.AccentText = src.AccentText;
            p.AccentSoft = src.AccentSoft;
            p.SecondaryFill = src.SecondaryFill;
            p.SecondaryHover = src.SecondaryHover;
            p.SecondaryBorder = src.SecondaryBorder;
            p.GhostHover = src.GhostHover;
            p.FieldFill = src.FieldFill;
            p.FieldBorder = src.FieldBorder;
            p.Track = src.Track;
            p.StatusCalmBg = src.StatusCalmBg;
            p.StatusCalmText = src.StatusCalmText;
            p.StatusWarnBg = src.StatusWarnBg;
            p.StatusWarnText = src.StatusWarnText;
            p.StatusDangerBg = src.StatusDangerBg;
            p.StatusDangerText = src.StatusDangerText;
            p.BarPastel = (Color[])src.BarPastel.Clone();
            p.BarOutline = src.BarOutline;
            p.BarSeparator = src.BarSeparator;
            p.CardGlassFill = src.CardFill;
            p.CardGlassAltFill = src.CardFillAlt;
            p.GlassOuterBorder = src.CardBorder;
            p.GlassInnerBorder = Color.FromArgb(0, 255, 255, 255);
            p.GlowColor = src.Accent;
            p.GlowAlpha = 0;
            p.GlowRadius = 0f;
            p.WindowOpacity = 1f;
            p.IsFrosted = false;
            p.FrostLevel = 0;
            p.HazeAlpha = 0;
            return p;
        }

        private static ThemePalette BuildHighContrast()
        {
            ThemePalette p = Clone(LightPalette);
            p.Theme = UiTheme.Dark;
            p.BackgroundTop = Color.Black;
            p.BackgroundBottom = Color.Black;
            p.BlobAlpha = 0;
            p.CardFill = Color.Black;
            p.CardFillAlt = Color.Black;
            p.CardBorder = Color.White;
            p.CardShadowAlpha = 0;
            p.Divider = Color.Silver;
            p.TextPrimary = Color.White;
            p.TextSecondary = Color.White;
            p.TextMuted = Color.Gainsboro;
            p.Accent = Color.Yellow;
            p.AccentDark = Color.Gold;
            p.AccentText = Color.Black;
            p.AccentSoft = Color.FromArgb(48, 255, 255, 0);
            p.SecondaryFill = Color.Black;
            p.SecondaryHover = Color.FromArgb(48, 255, 255, 0);
            p.SecondaryBorder = Color.White;
            p.GhostHover = Color.FromArgb(40, 255, 255, 0);
            p.FieldFill = Color.Black;
            p.FieldBorder = Color.White;
            p.Track = Color.FromArgb(64, 64, 64);
            p.StatusCalmBg = Color.Black;
            p.StatusCalmText = Color.LightGreen;
            p.StatusWarnBg = Color.Black;
            p.StatusWarnText = Color.Yellow;
            p.StatusDangerBg = Color.Black;
            p.StatusDangerText = Color.OrangeRed;
            p.BarPastel = new Color[] { Color.Gold, Color.LightSkyBlue, Color.Yellow, Color.Orange };
            p.BarOutline = Color.White;
            p.BarSeparator = Color.Black;
            p.CardGlassFill = Color.Black;
            p.CardGlassAltFill = Color.Black;
            p.GlassOuterBorder = Color.White;
            p.GlassInnerBorder = Color.White;
            p.GlowColor = Color.Transparent;
            p.GlowAlpha = 0;
            p.GlowRadius = 0f;
            p.WindowOpacity = 1f;
            p.IsFrosted = false;
            p.FrostLevel = 0;
            p.HazeAlpha = 0;
            return p;
        }

        private static ThemePalette BuildLight()
        {
            ThemePalette p = new ThemePalette();
            p.Theme = UiTheme.Light;
            p.BackgroundTop = C(0xF8FAFE);
            p.BackgroundBottom = C(0xEDF1FA);
            p.Blob1 = C(0xC9D9F6);
            p.Blob2 = C(0xDDD3F5);
            p.Blob3 = C(0xC8EBE1);
            p.BlobAlpha = 55;

            p.CardFill = C(0xFFFFFF);
            p.CardFillAlt = C(0xF5F7FB);
            p.CardBorder = C(0xE1E8F2);
            p.CardShadow = C(0x283A5C);
            p.CardShadowAlpha = 22;
            p.Divider = C(0xE8EDF5);

            p.TextPrimary = C(0x1B2638);
            p.TextSecondary = C(0x4F5E74);
            p.TextMuted = C(0x77869D);

            p.Accent = C(0x5C7DE5);
            p.AccentDark = C(0x4E6FD6);
            p.AccentText = Color.White;
            p.AccentSoft = C(0xE6EDFC);

            p.SecondaryFill = C(0xF2F5FB);
            p.SecondaryHover = C(0xE9EEF8);
            p.SecondaryBorder = C(0xDDE5F1);
            p.GhostHover = C(0xEEF2FA);

            p.FieldFill = C(0xF6F8FC);
            p.FieldBorder = C(0xDCE4F0);
            p.Track = C(0xD8E0EC);

            p.StatusCalmBg = C(0xE3F2E9);
            p.StatusCalmText = C(0x3E7A5B);
            p.StatusWarnBg = C(0xFAEFD9);
            p.StatusWarnText = C(0x946F2E);
            p.StatusDangerBg = C(0xF8E2E3);
            p.StatusDangerText = C(0xA15357);

            p.BarPastel = new Color[] { C(0x90B8E6), C(0x95CFB2), C(0xEFCE8B), C(0xE7A5AD) };
            p.BarOutline = C(0x283A5C);
            p.BarSeparator = C(0x4B5B73);
            p.CardGlassFill = p.CardFill;
            p.CardGlassAltFill = p.CardFillAlt;
            p.GlassOuterBorder = p.CardBorder;
            p.WindowOpacity = 1f;
            p.IsFrosted = false;
            return p;
        }

        private static ThemePalette BuildDark()
        {
            ThemePalette p = new ThemePalette();
            p.Theme = UiTheme.Dark;
            p.BackgroundTop = C(0x181E2A);
            p.BackgroundBottom = C(0x121722);
            p.Blob1 = C(0x28395C);
            p.Blob2 = C(0x342D57);
            p.Blob3 = C(0x1D3C3E);
            p.BlobAlpha = 120;

            p.CardFill = C(0x1F2534);
            p.CardFillAlt = C(0x252D3D);
            p.CardBorder = C(0x303A4E);
            p.CardShadow = Color.Black;
            p.CardShadowAlpha = 95;
            p.Divider = C(0x2A3244);

            p.TextPrimary = C(0xEFF3FA);
            p.TextSecondary = C(0xB5C1D4);
            p.TextMuted = C(0x8795AC);

            p.Accent = C(0x8AA4F2);
            p.AccentDark = C(0x7590E6);
            p.AccentText = C(0x0D1526);
            p.AccentSoft = C(0x2A3654);

            p.SecondaryFill = C(0x283142);
            p.SecondaryHover = C(0x303B4F);
            p.SecondaryBorder = C(0x39455B);
            p.GhostHover = C(0x293244);

            p.FieldFill = C(0x1A2030);
            p.FieldBorder = C(0x354158);
            p.Track = C(0x2A3346);

            p.StatusCalmBg = C(0x223A30);
            p.StatusCalmText = C(0x9AD2B0);
            p.StatusWarnBg = C(0x3C3322);
            p.StatusWarnText = C(0xE3C481);
            p.StatusDangerBg = C(0x412A2D);
            p.StatusDangerText = C(0xF0A6AA);

            p.BarPastel = new Color[] { C(0x83A9D6), C(0x8FC2A7), C(0xD6BB80), C(0xD09499) };
            p.BarOutline = Color.White;
            p.BarSeparator = C(0xDCE6F5);
            p.CardGlassFill = p.CardFill;
            p.CardGlassAltFill = p.CardFillAlt;
            p.GlassOuterBorder = p.CardBorder;
            p.WindowOpacity = 1f;
            p.IsFrosted = false;
            return p;
        }

        private static ThemePalette BuildGlassLight(ThemePalette src)
        {
            ThemePalette p = Clone(src);
            p.IsFrosted = true;
            p.BackgroundTop = C(0xE3EEFA);
            p.BackgroundBottom = C(0xF2E8F4);
            p.Blob1 = C(0xB9E1E8);
            p.Blob2 = C(0xCEC6F0);
            p.Blob3 = C(0xF6D7CB);
            p.BlobAlpha = 155;

            p.CardFill = C(0xF4F8FD);
            p.CardFillAlt = C(0xEAF1FA);
            p.CardBorder = C(0xFFFFFF);
            p.CardGlassFill = Color.FromArgb(212, 250, 252, 255);
            p.CardGlassAltFill = Color.FromArgb(200, 236, 244, 254);
            p.GlassOuterBorder = Color.FromArgb(70, 110, 140, 190);
            p.GlassInnerBorder = Color.FromArgb(150, 255, 255, 255);
            p.CardShadow = C(0x506996);
            p.CardShadowAlpha = 30;
            p.Divider = C(0xD6E1F0);

            p.TextPrimary = C(0x223046);
            p.TextSecondary = C(0x50617A);
            p.TextMuted = C(0x7B8BA3);

            p.Accent = C(0x5F7FE6);
            p.AccentDark = C(0x4F6FD6);
            p.AccentText = Color.White;
            p.AccentSoft = Color.FromArgb(205, 224, 235, 252);

            p.SecondaryFill = Color.FromArgb(215, 232, 240, 252);
            p.SecondaryHover = Color.FromArgb(240, 219, 232, 249);
            p.SecondaryBorder = Color.FromArgb(255, 206, 220, 240);
            p.GhostHover = Color.FromArgb(120, 225, 236, 250);

            p.FieldFill = C(0xECF1F9);
            p.FieldBorder = C(0xD2DDEC);
            p.Track = C(0xD4DFEE);

            p.BarPastel = new Color[] { C(0x90B8E6), C(0x95CFB2), C(0xEFCE8B), C(0xE7A5AD) };
            p.BarOutline = C(0x283A5C);
            p.BarSeparator = C(0x4B5B73);
            p.GlowColor = Color.White;
            p.GlowAlpha = 88;
            p.GlowRadius = UiScale.F(140f);
            p.WindowOpacity = 0.95f;
            p.FrostLevel = 45;
            p.HazeAlpha = 15;
            return p;
        }

        private static ThemePalette BuildGlassDark(ThemePalette src)
        {
            ThemePalette p = Clone(src);
            p.IsFrosted = true;
            p.BackgroundTop = C(0x1B2233);
            p.BackgroundBottom = C(0x131824);
            p.Blob1 = C(0x2F4A78);
            p.Blob2 = C(0x46396E);
            p.Blob3 = C(0x22545A);
            p.BlobAlpha = 170;

            p.CardFill = C(0x222B3C);
            p.CardFillAlt = C(0x283246);
            p.CardBorder = C(0x3C4A63);
            p.CardGlassFill = Color.FromArgb(190, 29, 39, 57);
            p.CardGlassAltFill = Color.FromArgb(175, 34, 45, 66);
            p.GlassOuterBorder = Color.FromArgb(95, 140, 168, 220);
            p.GlassInnerBorder = Color.FromArgb(80, 255, 255, 255);
            p.CardShadow = Color.Black;
            p.CardShadowAlpha = 100;
            p.Divider = C(0x2E394E);

            p.TextPrimary = C(0xF0F4FB);
            p.TextSecondary = C(0xB6C3D8);
            p.TextMuted = C(0x8695AE);

            p.Accent = C(0x93ACF5);
            p.AccentDark = C(0x7B94E9);
            p.AccentText = C(0x0E1524);
            p.AccentSoft = Color.FromArgb(190, 47, 61, 92);

            p.SecondaryFill = Color.FromArgb(200, 38, 49, 70);
            p.SecondaryHover = Color.FromArgb(235, 47, 60, 84);
            p.SecondaryBorder = Color.FromArgb(255, 54, 68, 94);
            p.GhostHover = Color.FromArgb(110, 42, 54, 76);

            p.FieldFill = C(0x1A2130);
            p.FieldBorder = C(0x354158);
            p.Track = C(0x2A3346);

            p.BarPastel = new Color[] { C(0x83A9D6), C(0x8FC2A7), C(0xD6BB80), C(0xD09499) };
            p.BarOutline = Color.White;
            p.BarSeparator = C(0xDCE6F5);
            p.GlowColor = C(0xB9CEFF);
            p.GlowAlpha = 62;
            p.GlowRadius = UiScale.F(140f);
            p.WindowOpacity = 0.95f;
            p.FrostLevel = 45;
            p.HazeAlpha = 7;
            return p;
        }
    }

    /// <summary>圆角矩形、颜色混合等 GDI+ 绘图辅助方法。</summary>
    internal static class DrawUtil
    {
        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.2f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180f, 90f);
            path.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            path.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        public static void FillRound(Graphics g, Brush brush, RectangleF r, float radius)
        {
            using (GraphicsPath path = RoundRect(r, radius))
            {
                g.FillPath(brush, path);
            }
        }

        public static void DrawRound(Graphics g, Pen pen, RectangleF r, float radius)
        {
            using (GraphicsPath path = RoundRect(r, radius))
            {
                g.DrawPath(pen, path);
            }
        }

        public static Color Blend(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color Alpha(Color c, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }
    }

    /// <summary>内存进度条的公共绘制逻辑，主界面、设置预览共用。</summary>
    internal static class BarRenderer
    {
        public static void Paint(Graphics g, RectangleF full, double percent, BarStyle style, ThemePalette pal)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            float radius = full.Height / 2f;
            using (GraphicsPath trackPath = DrawUtil.RoundRect(full, radius))
            {
                // 轨道底色：不透明的单一纯色，未填充部分不再叠加彩色或纹理，进度清晰可辨。
                using (SolidBrush tb = new SolidBrush(Color.FromArgb(255, pal.Track)))
                {
                    g.FillPath(tb, trackPath);
                }

                float pct = (float)Math.Max(0.0, Math.Min(100.0, percent));
                float fillW = full.Width * pct / 100f;

                // 只有已经使用的部分才着色：四段柔色（渐变或纯色）或经典单色。
                if (fillW > 0.6f)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(trackPath, CombineMode.Intersect);
                    g.SetClip(new RectangleF(full.X, full.Y, fillW, full.Height), CombineMode.Intersect);
                    PaintColors(g, full, style, pal, 255);

                    // 已填充区域的顶部柔和高光。
                    RectangleF sheenRect = new RectangleF(full.X, full.Y, full.Width, full.Height * 0.55f);
                    using (LinearGradientBrush sheen = new LinearGradientBrush(sheenRect,
                        Color.FromArgb(48, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(sheen, sheenRect);
                    }
                    g.Restore(state);
                }

                // 使用/未使用分界线。
                if (pct > 0.5f && pct < 99.5f)
                {
                    using (Pen mark = new Pen(Color.FromArgb(165, 255, 255, 255), 1.4f * u))
                    {
                        float bx = full.X + fillW;
                        g.DrawLine(mark, bx, full.Y + 3f * u, bx, full.Bottom - 3f * u);
                    }
                }

                // 四段之间的分隔刻度，仅在已着色部分显示。
                if (style != BarStyle.Classic)
                {
                    using (Pen sep = new Pen(DrawUtil.Alpha(pal.BarSeparator, style == BarStyle.PastelSolid ? 115 : 70), 1f * u))
                    {
                        for (int i = 1; i < 4; i++)
                        {
                            float x = full.X + full.Width * i / 4f;
                            if (x > full.X + fillW - 1f * u) break;
                            g.DrawLine(sep, x, full.Y + 4f * u, x, full.Bottom - 4f * u);
                        }
                    }
                }

                using (Pen border = new Pen(DrawUtil.Alpha(pal.BarOutline, 36), 1f * u))
                {
                    g.DrawPath(border, trackPath);
                }
            }
        }

        private static void PaintColors(Graphics g, RectangleF full, BarStyle style, ThemePalette pal, int alpha)
        {
            Color[] cs = pal.BarPastel;
            if (style == BarStyle.Classic)
            {
                Color c1 = DrawUtil.Alpha(DrawUtil.Blend(pal.Accent, Color.White, 0.10f), alpha);
                Color c2 = DrawUtil.Alpha(pal.AccentDark, alpha);
                using (LinearGradientBrush lg = new LinearGradientBrush(new PointF(full.X, full.Y), new PointF(full.Right, full.Y), c1, c2))
                {
                    g.FillRectangle(lg, full);
                }
                return;
            }

            if (style == BarStyle.PastelSolid)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x0 = full.X + full.Width * i / 4f;
                    float x1 = full.X + full.Width * (i + 1) / 4f;
                    using (SolidBrush b = new SolidBrush(DrawUtil.Alpha(cs[i], alpha)))
                    {
                        g.FillRectangle(b, x0, full.Y, x1 - x0 + 0.5f, full.Height);
                    }
                }
                return;
            }

            // 四段柔和渐变：每段以纯色为主，在 25%/50%/75% 附近用渐变平滑连接。
            using (LinearGradientBrush lg = new LinearGradientBrush(new PointF(full.X, full.Y), new PointF(full.Right, full.Y),
                DrawUtil.Alpha(cs[0], alpha), DrawUtil.Alpha(cs[3], alpha)))
            {
                ColorBlend blend = new ColorBlend();
                blend.Positions = new float[] { 0f, 0.16f, 0.34f, 0.41f, 0.59f, 0.66f, 0.84f, 1f };
                blend.Colors = new Color[]
                {
                    DrawUtil.Alpha(cs[0], alpha), DrawUtil.Alpha(cs[0], alpha),
                    DrawUtil.Alpha(cs[1], alpha), DrawUtil.Alpha(cs[1], alpha),
                    DrawUtil.Alpha(cs[2], alpha), DrawUtil.Alpha(cs[2], alpha),
                    DrawUtil.Alpha(cs[3], alpha), DrawUtil.Alpha(cs[3], alpha)
                };
                lg.InterpolationColors = blend;
                g.FillRectangle(lg, full);
            }
        }
    }
}
