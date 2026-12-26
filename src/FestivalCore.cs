// MemOpt festival engine (Full + Lite). No dependency on project-specific Settings/Loc types.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace MemOpt.Shared
{
    public enum FestivalKind
    {
        None = 0,
        Christmas = 1,
        Halloween = 2,
        SpringFestival = 3,
        AprilFools = 4,
        NationalDay = 5,
        MidAutumn = 6
    }

    public sealed class FestivalOptions
    {
        public bool MasterSwitch = true;
        public bool Christmas = true;
        public bool Halloween = true;
        public bool SpringFestival = true;
        public bool AprilFools = true;
        public bool NationalDay = true;
        public bool MidAutumn = true;
        public bool ReduceMotion = false;
        public string HalloweenWhitelist = "";
        public string HalloweenDismissDate = "";
        public int NationalEndMonth = 10;
        public int NationalEndDay = 5;
        public bool MidAutumnSingleDay = true;

        public FestivalOptions Clone()
        {
            FestivalOptions o = new FestivalOptions();
            o.MasterSwitch = MasterSwitch; o.Christmas = Christmas; o.Halloween = Halloween;
            o.SpringFestival = SpringFestival; o.AprilFools = AprilFools; o.NationalDay = NationalDay;
            o.MidAutumn = MidAutumn; o.ReduceMotion = ReduceMotion;
            o.HalloweenWhitelist = HalloweenWhitelist ?? ""; o.HalloweenDismissDate = HalloweenDismissDate ?? "";
            o.NationalEndMonth = NationalEndMonth; o.NationalEndDay = NationalEndDay;
            o.MidAutumnSingleDay = MidAutumnSingleDay;
            return o;
        }
    }

    public static class FestivalConfig
    {
        // Built-in pool used when the whitelist field is empty (no whitelist restriction).
        public static readonly string[] DefaultHalloweenSites = new string[]
        {
            "https://www.bing.com/",
            "https://www.wikipedia.org/",
            "https://www.bilibili.com/",
            "https://github.com/Neo-Lau-Zhang/Mem-Opt",
            "https://space.bilibili.com/18399586",
            "https://www.bilibili.com/video/BV1UT42167xb",
            "https://360.com/"
        };

        private static bool Bool(string v) { return v == "1" || string.Equals(v, "True", StringComparison.OrdinalIgnoreCase); }

        // Parses one ini key. Returns true when the key belongs to the festival section.
        public static bool TryParse(string key, string value, FestivalOptions o)
        {
            if (string.IsNullOrEmpty(key) || o == null) return false;
            string val = (value ?? "").Trim();
            switch (key)
            {
                case "festival.masterSwitch": o.MasterSwitch = Bool(val); return true;
                case "festival.christmas": o.Christmas = Bool(val); return true;
                case "festival.halloween": o.Halloween = Bool(val); return true;
                case "festival.springFestival": o.SpringFestival = Bool(val); return true;
                case "festival.aprilFools": o.AprilFools = Bool(val); return true;
                case "festival.nationalDay": o.NationalDay = Bool(val); return true;
                case "festival.midAutumn": o.MidAutumn = Bool(val); return true;
                case "festival.reduceMotion": o.ReduceMotion = Bool(val); return true;
                case "festival.halloween.randomWebsiteWhitelist": o.HalloweenWhitelist = val; return true;
                case "festival.halloween.dismissDate": o.HalloweenDismissDate = val; return true;
                case "festival.nationalDay.endMonth":
                {
                    int i; if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) o.NationalEndMonth = Math.Max(10, Math.Min(12, i));
                    return true;
                }
                case "festival.nationalDay.endDay":
                {
                    int i; if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out i)) o.NationalEndDay = Math.Max(1, Math.Min(31, i));
                    return true;
                }
                case "festival.midAutumn.singleDay": o.MidAutumnSingleDay = Bool(val); return true;
            }
            return false;
        }

        public static string[] Lines(FestivalOptions o)
        {
            return new string[]
            {
                "festival.masterSwitch=" + (o.MasterSwitch ? "True" : "False"),
                "festival.christmas=" + (o.Christmas ? "True" : "False"),
                "festival.halloween=" + (o.Halloween ? "True" : "False"),
                "festival.springFestival=" + (o.SpringFestival ? "True" : "False"),
                "festival.aprilFools=" + (o.AprilFools ? "True" : "False"),
                "festival.nationalDay=" + (o.NationalDay ? "True" : "False"),
                "festival.midAutumn=" + (o.MidAutumn ? "True" : "False"),
                "festival.reduceMotion=" + (o.ReduceMotion ? "True" : "False"),
                "festival.halloween.randomWebsiteWhitelist=" + (o.HalloweenWhitelist ?? ""),
                "festival.halloween.dismissDate=" + (o.HalloweenDismissDate ?? ""),
                "festival.nationalDay.endMonth=" + o.NationalEndMonth.ToString(CultureInfo.InvariantCulture),
                "festival.nationalDay.endDay=" + o.NationalEndDay.ToString(CultureInfo.InvariantCulture),
                "festival.midAutumn.singleDay=" + (o.MidAutumnSingleDay ? "True" : "False")
            };
        }

        // Strict whitelist parser: only absolute http/https URLs are returned.
        public static List<string> ParseWhitelist(string raw)
        {
            List<string> result = new List<string>();
            if (string.IsNullOrEmpty(raw)) return result;
            string[] parts = raw.Split(new char[] { ';', ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p0 in parts)
            {
                string p = p0.Trim();
                Uri u;
                if (!Uri.TryCreate(p, UriKind.Absolute, out u)) continue;
                if (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps) continue;
                if (!result.Contains(u.AbsoluteUri)) result.Add(u.AbsoluteUri);
            }
            return result;
        }

        // Empty whitelist means no whitelist restriction: jump to a built-in random site.
        // A non-empty whitelist restricts the jump to the listed sites only.
        public static List<string> ResolveRandomSites(string raw)
        {
            List<string> parsed = ParseWhitelist(raw);
            if (parsed.Count > 0) return parsed;
            return new List<string>(DefaultHalloweenSites);
        }
    }

    public static class FestivalCalendar
    {
        // 仅用于本地测试固定节日日期；生产环境保持 null，始终读取系统本地时间。
        internal static DateTime? TestNow = null;
        public static DateTime Now { get { return TestNow.HasValue ? TestNow.Value : DateTime.Now; } }

        private static ChineseLunisolarCalendar Lunar()
        {
            return new ChineseLunisolarCalendar();
        }

        // Returns the ordinary (leap-merged) lunar month 1..12 and whether the date is in a leap month.
        private static void LunarDate(DateTime dt, out int lunarYear, out int month, out int day, out bool leap)
        {
            ChineseLunisolarCalendar c = Lunar();
            lunarYear = c.GetYear(dt);
            int ordinal = c.GetMonth(dt);
            int leapOrdinal = c.GetLeapMonth(lunarYear);
            leap = leapOrdinal > 0 && ordinal == leapOrdinal;
            month = ordinal;
            if (leapOrdinal > 0 && ordinal >= leapOrdinal) month = ordinal - 1;
            day = c.GetDayOfMonth(dt);
        }

        private static bool SpringActive(DateTime d)
        {
            int y, m, day; bool leap;
            LunarDate(d, out y, out m, out day, out leap);
            if (m == 1 && day <= 15) return true; // 正月初一 to 十五
            if (m == 12 && !leap)
            {
                ChineseLunisolarCalendar c = Lunar();
                int lastOrdinal = c.GetMonthsInYear(y);
                // The last ordinal is always the 12th ordinary month; Chuxi is its final day.
                try { return day == c.GetDaysInMonth(y, lastOrdinal); } catch { return day >= 29; }
            }
            return false;
        }

        private static bool MidAutumnActive(DateTime d, FestivalOptions o)
        {
            int y, m, day; bool leap;
            LunarDate(d, out y, out m, out day, out leap);
            if (m != 8 || leap) return false;
            if (o != null && !o.MidAutumnSingleDay) return day >= 14 && day <= 16;
            return day == 15;
        }

        public static FestivalKind Active(DateTime local, FestivalOptions o)
        {
            if (o == null || !o.MasterSwitch) return FestivalKind.None;
            // Priority: Spring > Mid-Autumn > National Day > Halloween > Christmas > April Fools.
            if (o.SpringFestival && SpringActive(local)) return FestivalKind.SpringFestival;
            if (o.MidAutumn && MidAutumnActive(local, o)) return FestivalKind.MidAutumn;
            if (o.NationalDay)
            {
                int em = Math.Max(10, Math.Min(12, o.NationalEndMonth));
                int ed = Math.Max(1, Math.Min(DateTime.DaysInMonth(local.Year, em), o.NationalEndDay));
                DateTime end = new DateTime(local.Year, em, ed, 23, 59, 59);
                if (local >= new DateTime(local.Year, 10, 1) && local <= end) return FestivalKind.NationalDay;
            }
            if (o.Halloween)
            {
                if ((local.Month == 10 && local.Day >= 31) || (local.Month == 11 && local.Day <= 2)) return FestivalKind.Halloween;
            }
            if (o.Christmas && local.Month == 12 && local.Day >= 24 && local.Day <= 26) return FestivalKind.Christmas;
            if (o.AprilFools && local.Month == 4 && local.Day == 1) return FestivalKind.AprilFools;
            return FestivalKind.None;
        }

        public static string DebugLunar(DateTime d)
        {
            int y, m, day; bool leap;
            LunarDate(d, out y, out m, out day, out leap);
            return y + "-" + m + "-" + day + (leap ? "L" : "");
        }
    }

    public static class FestivalText
    {
        public static string T(string zh, string en, bool english) { return english ? en : zh; }

        public static string Name(FestivalKind k, bool en)
        {
            switch (k)
            {
                case FestivalKind.Christmas: return T("圣诞节", "Christmas", en);
                case FestivalKind.Halloween: return T("万圣节", "Halloween", en);
                case FestivalKind.SpringFestival: return T("春节", "Spring Festival", en);
                case FestivalKind.AprilFools: return T("愚人节效果", "April Fools effect", en);
                case FestivalKind.NationalDay: return T("国庆节", "National Day", en);
                case FestivalKind.MidAutumn: return T("中秋节", "Mid-Autumn Festival", en);
            }
            return "";
        }

        public static string Blessing(FestivalKind k, bool en)
        {
            switch (k)
            {
                case FestivalKind.MidAutumn: return T("月圆人团圆，中秋快乐！", "May the full moon bring you together. Happy Mid-Autumn Festival!", en);
                case FestivalKind.NationalDay: return T("山河锦绣，国泰民安。国庆快乐！", "Wishing you a peaceful and joyful National Day!", en);
                case FestivalKind.SpringFestival: return T("新春快乐，万事顺意！", "Happy Lunar New Year! Wishing you good luck all year round.", en);
                case FestivalKind.Christmas: return T("圣诞快乐，愿你被温暖包围。", "Merry Christmas! May your days be warm and bright.", en);
                case FestivalKind.Halloween: return T("万圣节快乐，小心捣蛋鬼！", "Happy Halloween! Watch out for little tricksters!", en);
                case FestivalKind.AprilFools: return T("愚人节快乐——这只是个玩笑。", "Happy April Fools' Day - just kidding!", en);
            }
            return "";
        }
    }

    public sealed class FestivalParticle
    {
        public int Type; // 1 snow, 2 osmanthus, 3 firework
        public float X, Y, VX, VY, Age, Life, Size, Rotation, Spin;
        public int ColorIndex;
    }

    public sealed class FestivalAnimator
    {
        private FestivalKind kind = FestivalKind.None;
        private bool reduceMotion, lite, dark;
        private readonly List<FestivalParticle> particles = new List<FestivalParticle>();
        private readonly Random rng = new Random();
        private DateTime lastUpdateUtc = DateTime.UtcNow;
        private DateTime lastSnowUtc = DateTime.MinValue;
        private DateTime lastMoonUtc = DateTime.MinValue;
        private DateTime fireworksStartUtc = DateTime.MinValue;
        private DateTime lastBurstUtc = DateTime.MinValue;
        private bool fireworksFinished = true;
        private DateTime lastAprilUtc = DateTime.MinValue;
        private DateTime aprilPhaseStartUtc = DateTime.UtcNow;
        private double aprilValue = -1;
        private const int MaxSnow = 120;
        private const int MaxOsmanthus = 40;
        private const int MaxFireworks = 120;

        public FestivalKind Kind { get { return kind; } }
        public bool ReduceMotion { get { return reduceMotion; } }
        public bool IsLite { get { return lite; } }
        public bool IsDark { get { return dark; } }
        public double TimeSeconds { get; private set; }
        public int ParticleCount { get { return particles.Count; } }

        public void Configure(FestivalKind k, bool reduce, bool isLite, bool isDark)
        {
            bool changed = k != kind;
            kind = k; reduceMotion = reduce; lite = isLite; dark = isDark;
            if (changed)
            {
                particles.Clear();
                fireworksFinished = true;
                fireworksStartUtc = DateTime.MinValue;
                aprilValue = -1;
                lastAprilUtc = DateTime.MinValue;
                aprilPhaseStartUtc = DateTime.UtcNow;
                if (k == FestivalKind.SpringFestival && !reduce && !lite) StartFireworks();
            }
        }

        private double ElapsedMs(DateTime now, DateTime start)
        {
            if (start == DateTime.MinValue) return 0;
            return Math.Max(0, (now - start).TotalMilliseconds);
        }

        public void StartFireworks()
        {
            if (lite || reduceMotion) return;
            DateTime now = DateTime.UtcNow;
            fireworksStartUtc = now;
            lastBurstUtc = DateTime.MinValue;
            fireworksFinished = false;
        }

        public bool FireworksActive
        {
            get
            {
                if (lite || reduceMotion || fireworksFinished || fireworksStartUtc == DateTime.MinValue) return false;
                double ms = (DateTime.UtcNow - fireworksStartUtc).TotalMilliseconds;
                return ms < 4700; // 3-10s allowed; 4.7s by default
            }
        }

        public void SkipFireworks()
        {
            fireworksFinished = true;
            for (int i = particles.Count - 1; i >= 0; i--) if (particles[i].Type == 3) particles.RemoveAt(i);
        }

        public void SpawnSnow(Point p, Rectangle bounds)
        {
            if (kind != FestivalKind.Christmas || reduceMotion) return;
            DateTime now = DateTime.UtcNow;
            if ((now - lastSnowUtc).TotalMilliseconds < 80) return;
            lastSnowUtc = now;
            int n = lite ? rng.Next(1, 4) : rng.Next(2, 9); // Lite: 1..3, Full: 2..8 flakes per click
            for (int i = 0; i < n && particles.Count < MaxSnow; i++)
            {
                FestivalParticle f = new FestivalParticle();
                f.Type = 1;
                f.X = Math.Max(4, Math.Min(bounds.Width - 4, p.X + (float)(rng.NextDouble() * 40 - 20)));
                f.Y = Math.Max(4, Math.Min(bounds.Height - 4, p.Y + (float)(rng.NextDouble() * 30 - 15)));
                f.VX = (float)(rng.NextDouble() * 28 - 14);
                f.VY = (float)(16 + rng.NextDouble() * 24);
                f.Size = (float)(5 + rng.NextDouble() * 8);
                f.Life = (float)(1.5 + rng.NextDouble() * 2.5);
                f.Spin = (float)(rng.NextDouble() * 180 - 90);
                particles.Add(f);
            }
        }

        public void SpawnOsmanthus(Point p, Rectangle bounds)
        {
            if (kind != FestivalKind.MidAutumn || reduceMotion) return;
            DateTime now = DateTime.UtcNow;
            if ((now - lastMoonUtc).TotalMilliseconds < 30000) return;
            lastMoonUtc = now;
            int n = lite ? rng.Next(2, 5) : rng.Next(5, 11); // Lite: 2..4, Full: 5..10 flowers per click
            for (int i = 0; i < n && particles.Count < MaxOsmanthus; i++)
            {
                FestivalParticle f = new FestivalParticle();
                f.Type = 2;
                f.X = p.X + (float)(rng.NextDouble() * 24 - 12);
                f.Y = p.Y + (float)(rng.NextDouble() * 16 - 8);
                f.VX = (float)(rng.NextDouble() * 46 - 23);
                f.VY = (float)(-24 - rng.NextDouble() * 28);
                f.Size = (float)(4 + rng.NextDouble() * 4);
                f.Life = (float)(2.0 + rng.NextDouble() * 1.0);
                f.Spin = (float)(rng.NextDouble() * 240 - 120);
                particles.Add(f);
            }
        }

        public double AprilDisplay(double real, DateTime now)
        {
            if (kind != FestivalKind.AprilFools) return real;
            if (!lite && reduceMotion) return real;
            int interval = reduceMotion ? 30000 : (lite ? 5000 : 2000);
            if (aprilValue < 0 || (now - lastAprilUtc).TotalMilliseconds >= interval)
            {
                lastAprilUtc = now;
                if (lite)
                {
                    double v = real + (rng.NextDouble() * 16 - 8);
                    aprilValue = Math.Max(0, Math.Min(100, v));
                }
                else aprilValue = rng.NextDouble() * 100;
            }
            return aprilValue;
        }

        public string AprilBarPhase(DateTime now)
        {
            int phase = (int)((now - aprilPhaseStartUtc).TotalSeconds / 5);
            return phase.ToString(CultureInfo.InvariantCulture);
        }

        public bool HasAnimation
        {
            get
            {
                if (kind == FestivalKind.None || kind == FestivalKind.AprilFools) return false;
                if (reduceMotion) return false;
                if (particles.Count > 0 || FireworksActive) return true;
                if (kind == FestivalKind.Halloween || kind == FestivalKind.NationalDay || kind == FestivalKind.SpringFestival) return true;
                return false;
            }
        }

        private void AddFireworkBurst(Rectangle bounds, DateTime now)
        {
            int baseX = rng.Next((int)(bounds.Width * 0.12), Math.Max((int)(bounds.Width * 0.88), (int)(bounds.Width * 0.12) + 2));
            int baseY = rng.Next((int)(bounds.Height * 0.10), Math.Max((int)(bounds.Height * 0.45), (int)(bounds.Height * 0.10) + 2));
            int count = rng.Next(16, 27);
            for (int i = 0; i < count && particles.Count < MaxFireworks; i++)
            {
                double ang = rng.NextDouble() * Math.PI * 2;
                double speed = 55 + rng.NextDouble() * 125;
                FestivalParticle f = new FestivalParticle();
                f.Type = 3;
                f.X = baseX; f.Y = baseY;
                f.VX = (float)(Math.Cos(ang) * speed); f.VY = (float)(Math.Sin(ang) * speed);
                f.Size = (float)(1.6 + rng.NextDouble() * 1.8);
                f.Life = (float)(0.65 + rng.NextDouble() * 0.75);
                f.ColorIndex = rng.Next(0, 5);
                particles.Add(f);
            }
        }

        public void Update(Rectangle bounds)
        {
            DateTime now = DateTime.UtcNow;
            double dt = (now - lastUpdateUtc).TotalSeconds;
            lastUpdateUtc = now;
            if (dt < 0) dt = 0; if (dt > 0.2) dt = 0.2;
            TimeSeconds += dt;

            if (FireworksActive)
            {
                if (lastBurstUtc == DateTime.MinValue || (now - lastBurstUtc).TotalMilliseconds > 260)
                {
                    lastBurstUtc = now;
                    AddFireworkBurst(bounds, now);
                }
            }
            else
            {
                fireworksFinished = true;
            }

            for (int i = particles.Count - 1; i >= 0; i--)
            {
                FestivalParticle f = particles[i];
                f.Age += (float)dt;
                f.Rotation += f.Spin * (float)dt;
                if (f.Type == 3) f.VY += (float)(95 * dt);
                f.X += f.VX * (float)dt;
                f.Y += f.VY * (float)dt;
                if (f.Type == 1)
                {
                    // gentle sideways sway for snow
                    f.X += (float)(Math.Sin((f.Age + f.Y * 0.01) * 3) * 12 * dt);
                }
                if (f.Age >= f.Life) particles.RemoveAt(i);
            }
        }

        /// <summary>绘制位于内容背后的节日装饰；调用方可自行按 DPI 缩放坐标。</summary>
        public void PaintBackdrop(Graphics g, Rectangle bounds, bool isEnglish)
        {
            if (kind == FestivalKind.None) return;
            english = isEnglish;
            PaintDecor(g, bounds, english);
        }

        private bool english;

        /// <summary>绘制位于内容上方的节日徽章、粒子和烟花跳过提示。</summary>
        public void Paint(Graphics g, Rectangle bounds, bool isEnglish, RectangleF badgeRect, RectangleF moonRect)
        {
            english = isEnglish;
            if (kind == FestivalKind.None) return;
            PaintBadge(g, badgeRect, moonRect, english);
            PaintParticles(g, bounds);
            if (!FireworksActive || reduceMotion || lite) return;
            // A small, unobtrusive skip hint; clicking the window background skips the show.
            RectangleF hint = new RectangleF(bounds.Width - 150, bounds.Height - 22, 140, 16);
            using (Font f = new Font("Microsoft YaHei UI", 7.5f, FontStyle.Regular, GraphicsUnit.Point))
            {
                TextRenderer.DrawText(g, FestivalText.T("点击空白处跳过烟花", "Click background to skip", english), f, Rectangle.Round(hint),
                    dark ? Color.FromArgb(210, 235, 240) : Color.FromArgb(70, 93, 115),
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }

        private Color A(Color c, int alpha) { return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c); }

        private void PaintDecor(Graphics g, Rectangle bounds, bool english)
        {
            float t = (float)TimeSeconds;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                if (kind == FestivalKind.Christmas)
                {
                    Color c = dark ? Color.FromArgb(90, 210, 225, 235) : Color.FromArgb(55, 170, 65, 75);
                    DrawSnowflake(g, 28, 92, 13, c, 0);
                    DrawSnowflake(g, bounds.Width - 26, 198, 15, c, 15);
                    DrawSnowflake(g, 36, bounds.Height - 42, 11, c, 30);
                    DrawSnowflake(g, bounds.Width - 36, bounds.Height - 54, 10, c, 45);
                }
                else if (kind == FestivalKind.Halloween)
                {
                    Color web = dark ? Color.FromArgb(95, 220, 220, 235) : Color.FromArgb(60, 50, 62, 90);
                    DrawWeb(g, 0, 0, 92, 82, false, web);
                    DrawWeb(g, bounds.Width, 0, 92, 82, true, web);
                    DrawPumpkin(g, 32, bounds.Height - 32, 25, false);
                    DrawPumpkin(g, bounds.Width - 34, bounds.Height - 34, 22, true);
                    DrawCandle(g, bounds.Width / 2, bounds.Height - 16, 10, 30, t);
                    DrawSpider(g, bounds, t);
                }
                else if (kind == FestivalKind.SpringFestival)
                {
                    Color red = Color.FromArgb(220, 198, 40, 40);
                    Color gold = Color.FromArgb(225, 255, 213, 79);
                    DrawLantern(g, 42, 0, 28, 34, 0, red, gold);
                    DrawLantern(g, bounds.Width - 42, 0, 28, 34, 0, red, gold);
                    DrawLantern(g, 28, 86, 22, 27, 0, red, gold);
                    DrawLantern(g, bounds.Width - 28, 86, 22, 27, 0, red, gold);
                }
                else if (kind == FestivalKind.NationalDay)
                {
                    DrawNationalBanner(g, bounds);
                    float sway = reduceMotion ? 0 : (float)(Math.Sin(t * 1.7) * 5.0);
                    Color red = Color.FromArgb(225, 198, 40, 40);
                    Color gold = Color.FromArgb(235, 255, 213, 79);
                    DrawLantern(g, 28 + sway, 70, 22, 30, 0, red, gold);
                    DrawLantern(g, 28 - sway, 176, 18, 25, 0, red, gold);
                    DrawLantern(g, bounds.Width - 28 - sway, 70, 22, 30, 0, red, gold);
                    DrawLantern(g, bounds.Width - 28 + sway, 176, 18, 25, 0, red, gold);
                }
                else if (kind == FestivalKind.MidAutumn)
                {
                    DrawOsmanthusSprig(g, bounds.Width - 70, bounds.Height - 50, 18);
                    DrawOsmanthusSprig(g, 26, bounds.Height - 60, 13);
                }
                else if (kind == FestivalKind.AprilFools)
                {
                    Color[] colors = new Color[] { Color.FromArgb(180, 255, 82, 82), Color.FromArgb(180, 255, 196, 57), Color.FromArgb(180, 88, 196, 255), Color.FromArgb(180, 178, 102, 255), Color.FromArgb(180, 71, 209, 143) };
                    for (int i = 0; i < 26; i++)
                    {
                        float x = (float)((i * 97 + 23) % Math.Max(1, bounds.Width));
                        float y = (float)((i * 61 + 11) % Math.Max(1, bounds.Height));
                        using (SolidBrush b = new SolidBrush(colors[i % colors.Length]))
                        {
                            g.FillEllipse(b, x, y, 3 + (i % 3), 3 + (i % 3));
                        }
                    }
                }
            }
            finally { g.SmoothingMode = old; }
        }

        /// <summary>绘制前台中秋满月：位于右上角，使用逻辑坐标（调用方负责 DPI 缩放）。</summary>
        public void PaintMoon(Graphics g, Rectangle bounds)
        {
            if (kind != FestivalKind.MidAutumn) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                float mx = bounds.Width - 92f;
                float my = 78f;
                RectangleF moon = new RectangleF(mx, my, 74, 74);
                using (GraphicsPath glow = new GraphicsPath())
                {
                    glow.AddEllipse(mx - 10, my - 10, 94, 94);
                    using (PathGradientBrush pgb = new PathGradientBrush(glow))
                    {
                        pgb.CenterColor = Color.FromArgb(dark ? 80 : 70, 255, 224, 130);
                        pgb.SurroundColors = new Color[] { Color.FromArgb(0, 255, 224, 130) };
                        g.FillPath(pgb, glow);
                    }
                }
                using (SolidBrush mb = new SolidBrush(Color.FromArgb(232, 255, 236, 170))) g.FillEllipse(mb, moon);
                DrawRabbit(g, moon.X + 36, moon.Y + 38, 0.72f, Color.FromArgb(205, 255, 255, 255));
                DrawOsmanthusSprig(g, mx + 66, my + 88, 14);
            }
            finally { g.SmoothingMode = old; }
        }

        private void DrawNationalBanner(Graphics g, Rectangle bounds)
        {
            float bh = 26f;
            using (LinearGradientBrush bg = new LinearGradientBrush(new PointF(0, 0), new PointF(bounds.Width, 0),
                Color.FromArgb(224, 168, 24, 32), Color.FromArgb(230, 198, 40, 40)))
            {
                g.FillRectangle(bg, 0, 0, bounds.Width, bh);
            }
            using (SolidBrush line = new SolidBrush(Color.FromArgb(215, 255, 214, 102)))
                g.FillRectangle(line, 0, bh - 1.5f, bounds.Width, 1.5f);
            string[] slogansZh = new string[] { "欢度国庆 · 祝福祖国繁荣昌盛", "山河锦绣 · 国泰民安", "盛世华诞 · 举国同庆" };
            string[] slogansEn = new string[] { "Happy National Day", "Wishing peace and prosperity", "Celebrating together" };
            int idx = reduceMotion ? 0 : ((int)(TimeSeconds / 4.0)) % slogansZh.Length;
            string slogan = english ? slogansEn[idx] : slogansZh[idx];
            using (Font f = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Bold, GraphicsUnit.Point))
            {
                TextRenderer.DrawText(g, slogan, f, new Rectangle(0, 0, bounds.Width, (int)bh), Color.FromArgb(255, 246, 216, 140),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private void DrawSnowflake(Graphics g, float cx, float cy, float r, Color c, float rotDeg)
        {
            using (Pen p = new Pen(c, 1.3f))
            {
                p.StartCap = LineCap.Round; p.EndCap = LineCap.Round;
                for (int i = 0; i < 6; i++)
                {
                    double a = (rotDeg + i * 60) * Math.PI / 180.0;
                    float x = cx + (float)Math.Cos(a) * r;
                    float y = cy + (float)Math.Sin(a) * r;
                    g.DrawLine(p, cx, cy, x, y);
                    float bx = cx + (float)Math.Cos(a) * r * 0.62f;
                    float by = cy + (float)Math.Sin(a) * r * 0.62f;
                    double a1 = a + 0.7, a2 = a - 0.7;
                    g.DrawLine(p, bx, by, bx + (float)Math.Cos(a1) * r * 0.26f, by + (float)Math.Sin(a1) * r * 0.26f);
                    g.DrawLine(p, bx, by, bx + (float)Math.Cos(a2) * r * 0.26f, by + (float)Math.Sin(a2) * r * 0.26f);
                }
            }
        }

        private void DrawWeb(Graphics g, float cornerX, float cornerY, float w, float h, bool right, Color c)
        {
            float dir = right ? -1 : 1;
            using (Pen p = new Pen(c, 1f))
            {
                for (int i = 0; i <= 4; i++)
                {
                    double ang = (i * 22.5) * Math.PI / 180.0;
                    float ex = cornerX + dir * (float)Math.Cos(ang) * w;
                    float ey = cornerY + (float)Math.Sin(ang) * h;
                    g.DrawLine(p, cornerX, cornerY, ex, ey);
                }
                for (int k = 1; k <= 3; k++)
                {
                    RectangleF r = new RectangleF(cornerX - dir * w * 0.25f * k, cornerY - h * 0.05f * k, dir * w * 0.55f * k, h * 0.55f * k);
                    if (r.Width < 0) { r.X += r.Width; r.Width = -r.Width; }
                    if (r.Height < 0) { r.Y += r.Height; r.Height = -r.Height; }
                    g.DrawArc(p, r, 0, 90);
                }
            }
        }

        private void DrawPumpkin(Graphics g, float cx, float cy, float r, bool flip)
        {
            using (SolidBrush body = new SolidBrush(Color.FromArgb(205, 235, 125, 36)))
            {
                g.FillEllipse(body, cx - r, cy - r * 0.78f, r * 2, r * 1.56f);
            }
            using (Pen rib = new Pen(Color.FromArgb(120, 160, 70, 15), 1.2f))
            {
                g.DrawEllipse(rib, cx - r * 0.52f, cy - r * 0.78f, r * 1.04f, r * 1.56f);
                g.DrawEllipse(rib, cx - r, cy - r * 0.78f, r * 2, r * 1.56f);
            }
            using (SolidBrush stem = new SolidBrush(Color.FromArgb(220, 72, 108, 45)))
                g.FillRectangle(stem, cx - 2, cy - r * 0.78f - 6, 5, 8);
            using (SolidBrush face = new SolidBrush(Color.FromArgb(220, 55, 22, 16)))
            {
                float eyeDx = flip ? -1 : 1;
                g.FillPolygon(face, new PointF[] { new PointF(cx - r * 0.42f, cy - r * 0.22f), new PointF(cx - r * 0.18f, cy - r * 0.22f), new PointF(cx - r * 0.30f, cy - r * 0.42f) });
                g.FillPolygon(face, new PointF[] { new PointF(cx + r * 0.18f, cy - r * 0.22f), new PointF(cx + r * 0.42f, cy - r * 0.22f), new PointF(cx + r * 0.30f, cy - r * 0.42f) });
                GraphicsPath mouth = new GraphicsPath();
                mouth.AddPolygon(new PointF[] { new PointF(cx - r * 0.45f, cy + r * 0.15f), new PointF(cx + r * 0.45f, cy + r * 0.15f), new PointF(cx + r * 0.24f, cy + r * 0.38f), new PointF(cx - r * 0.24f, cy + r * 0.38f) });
                g.FillPath(face, mouth);
                mouth.Dispose();
            }
        }

        private void DrawCandle(Graphics g, float cx, float baseY, float w, float h, float t)
        {
            float flicker = (reduceMotion || lite) ? 0 : (float)Math.Sin(t * 7.3) * 2.0f;
            using (SolidBrush wax = new SolidBrush(Color.FromArgb(225, 250, 243, 224)))
                g.FillRectangle(wax, cx - w / 2, baseY - h, w, h);
            using (Pen wick = new Pen(Color.FromArgb(160, 70, 50, 30), 1f))
                g.DrawLine(wick, cx, baseY - h, cx, baseY - h - 4);
            RectangleF flame = new RectangleF(cx - 3.5f, baseY - h - 14 - flicker, 7 + flicker * 0.3f, 12 + flicker);
            using (SolidBrush fb = new SolidBrush(Color.FromArgb(235, 255, 178, 42)))
                g.FillEllipse(fb, flame);
            using (SolidBrush core = new SolidBrush(Color.FromArgb(240, 255, 244, 170)))
                g.FillEllipse(core, cx - 1.8f, baseY - h - 10 - flicker, 3.6f, 6);
            using (Pen p = new Pen(Color.FromArgb(120, 100, 70, 40), 1f))
                g.DrawArc(p, cx - 28, baseY - 2, 56, 14, 0, 180);
        }

        private void DrawSpider(Graphics g, Rectangle bounds, float t)
        {
            // Small spider slowly travelling across the top edge.
            float x = (float)((t * 18.0) % Math.Max(1, bounds.Width));
            float y = 12 + (float)Math.Sin(t * 2.0) * 3;
            using (Pen leg = new Pen(Color.FromArgb(150, 30, 20, 40), 1f))
            {
                g.DrawLine(leg, x - 5, y - 3, x - 11, y - 7);
                g.DrawLine(leg, x - 5, y, x - 12, y);
                g.DrawLine(leg, x - 5, y + 3, x - 11, y + 7);
                g.DrawLine(leg, x + 5, y - 3, x + 11, y - 7);
                g.DrawLine(leg, x + 5, y, x + 12, y);
                g.DrawLine(leg, x + 5, y + 3, x + 11, y + 7);
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(160, 45, 25, 55)))
            {
                g.FillEllipse(b, x - 4, y - 4, 8, 8);
                g.FillEllipse(b, x - 6, y - 2, 5, 6);
            }
        }

        private void DrawLantern(Graphics g, float cx, float top, float w, float h, float sway, Color body, Color gold)
        {
            using (Pen line = new Pen(A(gold, 200), 1.2f))
                g.DrawLine(line, cx, top, cx, top + 10);
            RectangleF r = new RectangleF(cx - w / 2, top + 10, w, h);
            using (SolidBrush b = new SolidBrush(body))
            {
                using (GraphicsPath p = new GraphicsPath())
                {
                    p.AddEllipse(r.X, r.Y, r.Width, r.Height);
                    g.FillPath(b, p);
                }
            }
            using (Pen rib = new Pen(A(gold, 160), 1f))
            {
                g.DrawEllipse(rib, r.X + r.Width * 0.25f, r.Y + 1, r.Width * 0.5f, r.Height - 2);
                g.DrawLine(rib, r.X, r.Y + r.Height * 0.5f, r.Right, r.Y + r.Height * 0.5f);
            }
            using (SolidBrush cap = new SolidBrush(gold))
            {
                g.FillRectangle(cap, cx - w * 0.32f, r.Y - 2, w * 0.64f, 4);
                g.FillRectangle(cap, cx - w * 0.28f, r.Bottom - 2, w * 0.56f, 4);
            }
            using (Pen tassel = new Pen(gold, 1.4f))
            {
                for (int i = -2; i <= 2; i++) g.DrawLine(tassel, cx + i * 1.6f, r.Bottom + 2, cx + i * 2.1f, r.Bottom + 12);
            }
        }

        private void DrawRabbit(Graphics g, float cx, float cy, float s, Color c)
        {
            using (SolidBrush b = new SolidBrush(c))
            {
                g.FillEllipse(b, cx - 6 * s, cy - 2 * s, 16 * s, 12 * s); // body
                g.FillEllipse(b, cx + 4 * s, cy - 9 * s, 10 * s, 9 * s); // head
                g.FillEllipse(b, cx + 6 * s, cy - 20 * s, 3.2f * s, 12 * s); // ears
                g.FillEllipse(b, cx + 10 * s, cy - 19 * s, 3.2f * s, 11 * s);
                g.FillEllipse(b, cx - 7 * s, cy + 5 * s, 4 * s, 3 * s); // tail
            }
            using (SolidBrush eye = new SolidBrush(Color.FromArgb(190, 110, 85, 45)))
                g.FillEllipse(eye, cx + 10.5f * s, cy - 7 * s, 1.7f * s, 1.7f * s);
        }

        private void DrawOsmanthusSprig(Graphics g, float x, float y, float r)
        {
            using (Pen stem = new Pen(Color.FromArgb(160, 120, 95, 40), 1.2f))
            {
                g.DrawLine(stem, x, y, x - r * 0.2f, y - r);
                g.DrawLine(stem, x - r * 0.2f, y - r * 0.5f, x + r * 0.55f, y - r * 0.9f);
                g.DrawLine(stem, x - r * 0.2f, y - r * 0.7f, x - r * 0.8f, y - r * 1.1f);
            }
            using (SolidBrush flower = new SolidBrush(Color.FromArgb(215, 249, 168, 37)))
            {
                for (int i = 0; i < 9; i++)
                {
                    float fx = x - r * 0.8f + (i * 7.3f % (r * 1.6f));
                    float fy = y - r * 1.15f + (i * 4.7f % (r * 0.8f));
                    g.FillEllipse(flower, fx, fy, 3.4f, 3.4f);
                }
            }
        }

        private void PaintBadge(Graphics g, RectangleF badge, RectangleF moon, bool english)
        {
            if (badge.Width <= 0) return;
            Color accent, text;
            switch (kind)
            {
                case FestivalKind.Christmas: accent = Color.FromArgb(235, 46, 125, 50); text = Color.White; break;
                case FestivalKind.Halloween: accent = Color.FromArgb(235, 245, 124, 0); text = Color.FromArgb(255, 255, 255); break;
                case FestivalKind.SpringFestival: accent = Color.FromArgb(235, 198, 40, 40); text = Color.FromArgb(255, 255, 240); break;
                case FestivalKind.AprilFools: accent = Color.FromArgb(235, 156, 39, 176); text = Color.White; break;
                case FestivalKind.NationalDay: accent = Color.FromArgb(235, 198, 40, 40); text = Color.FromArgb(255, 240, 190); break;
                default: accent = Color.FromArgb(235, 40, 62, 120); text = Color.FromArgb(255, 244, 205); break;
            }
            using (SolidBrush b = new SolidBrush(accent))
            {
                using (GraphicsPath p = RoundRect(badge, badge.Height / 2))
                    g.FillPath(b, p);
            }
            float ix = badge.X + 6, iy = badge.Y + (badge.Height - 14) / 2;
            if (kind == FestivalKind.Christmas) DrawSnowflake(g, ix + 7, iy + 7, 6, Color.White, 0);
            else if (kind == FestivalKind.Halloween) { using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 255, 190, 70))) g.FillEllipse(b, ix, iy + 1, 14, 12); using (SolidBrush b = new SolidBrush(Color.White)) { g.FillEllipse(b, ix + 3, iy + 4, 2.5f, 2.5f); g.FillEllipse(b, ix + 8.5f, iy + 4, 2.5f, 2.5f); } }
            else if (kind == FestivalKind.SpringFestival || kind == FestivalKind.NationalDay)
            {
                DrawLantern(g, ix + 7, iy - 4, 12, 14, 0, Color.FromArgb(255, 255, 200, 70), Color.FromArgb(255, 255, 225, 110));
            }
            else if (kind == FestivalKind.MidAutumn)
            {
                using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 255, 226, 130))) g.FillEllipse(b, ix, iy, 14, 14);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(240, 110, 100, 160))) g.FillEllipse(b, ix + 2, iy + 2, 3, 3);
            }
            else if (kind == FestivalKind.AprilFools)
            {
                using (SolidBrush b = new SolidBrush(Color.White)) g.FillEllipse(b, ix + 1, iy, 13, 13);
                using (Font f = new Font("Segoe UI", 9f, FontStyle.Bold, GraphicsUnit.Point))
                    TextRenderer.DrawText(g, "!", f, Rectangle.Round(new RectangleF(ix + 1, iy - 1, 13, 14)), accent, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            using (Font f = new Font("Microsoft YaHei UI", 8f, FontStyle.Bold, GraphicsUnit.Point))
            {
                RectangleF tr = new RectangleF(badge.X + 24, badge.Y, badge.Width - 28, badge.Height);
                TextRenderer.DrawText(g, FestivalText.Name(kind, english), f, Rectangle.Round(tr), text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }

        private void PaintParticles(Graphics g, Rectangle bounds)
        {
            if (particles.Count == 0) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            try
            {
                foreach (FestivalParticle f in particles)
                {
                    float a = f.Life <= 0 ? 0 : Math.Max(0f, Math.Min(1f, 1f - f.Age / f.Life));
                    if (f.Type == 1)
                    {
                        int alpha = (int)(220 * a);
                        Color fill = dark ? Color.FromArgb(alpha, 255, 255, 255) : Color.FromArgb(alpha, 205, 226, 250);
                        Color edge = dark ? Color.FromArgb(alpha / 2, 170, 215, 235) : Color.FromArgb(alpha / 2, 130, 170, 215);
                        using (SolidBrush b = new SolidBrush(fill)) g.FillEllipse(b, f.X, f.Y, f.Size, f.Size);
                        using (Pen p = new Pen(edge, 1f)) g.DrawEllipse(p, f.X, f.Y, f.Size, f.Size);
                    }
                    else if (f.Type == 2)
                    {
                        Color c = Color.FromArgb((int)(230 * a), 250, 178, 46);
                        using (SolidBrush b = new SolidBrush(c))
                        {
                            g.FillEllipse(b, f.X, f.Y, f.Size, f.Size);
                            g.FillEllipse(b, f.X + f.Size * 0.4f, f.Y - f.Size * 0.35f, f.Size * 0.6f, f.Size * 0.6f);
                        }
                    }
                    else if (f.Type == 3)
                    {
                        Color[] cols = new Color[] { Color.FromArgb(255, 255, 211, 92), Color.FromArgb(255, 255, 102, 102), Color.FromArgb(255, 115, 210, 255), Color.FromArgb(255, 186, 140, 255), Color.FromArgb(255, 120, 235, 165) };
                        Color c = cols[f.ColorIndex % cols.Length];
                        using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(245 * a), c)))
                            g.FillEllipse(b, f.X, f.Y, f.Size + 1.5f, f.Size + 1.5f);
                        using (Pen p = new Pen(Color.FromArgb((int)(90 * a), c), 1f))
                            g.DrawLine(p, f.X, f.Y, f.X - f.VX * 0.035f, f.Y - f.VY * 0.035f);
                    }
                }
            }
            finally { g.SmoothingMode = old; }
        }

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            float d = Math.Max(1f, Math.Min(radius * 2f, Math.Min(r.Width, r.Height)));
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }
}
