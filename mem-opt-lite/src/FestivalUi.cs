using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace MemOpt.Shared
{
    // Modeless Trick-or-Treat dialog. All external links require explicit confirmation.
    public sealed class FestivalDialog : Form
    {
        private readonly bool english;
        private readonly string sponsorUrl;
        private readonly List<string> whitelist;
        private readonly Action onDismissToday;
        private readonly Action<string> openUrl;
        private readonly Label lblDisclaimer;
        private readonly Button btnCandy;
        private readonly Button btnTrick;
        private readonly Button btnContinue;
        private readonly CheckBox chkDismiss;
        private readonly Timer waitTimer;
        private readonly Random rng = new Random();
        private int remaining = 5;
        private bool openReady;

        private string T(string zh, string en) { return english ? en : zh; }

        public FestivalDialog(bool isEnglish, string sponsorPage, string whitelistRaw, Action dismissToday, Action<string> opener)
        {
            english = isEnglish;
            sponsorUrl = sponsorPage;
            whitelist = FestivalConfig.ParseWhitelist(whitelistRaw);
            onDismissToday = dismissToday;
            openUrl = opener;

            Text = T("万圣节 · 不给糖就捣蛋", "Halloween · Trick or Treat");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            int w = english ? 580 : 480;
            ClientSize = new Size(w, 270);
            BackColor = Color.FromArgb(44, 26, 66);
            ForeColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            try { Icon = null; } catch { }

            Label title = new Label();
            title.Text = T("不给糖就捣蛋！", "Trick or Treat!");
            title.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold, GraphicsUnit.Point);
            title.AutoSize = false; title.Bounds = new Rectangle(24, 18, w - 76, 36);
            title.ForeColor = Color.FromArgb(255, 196, 92);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = T("今天是万圣节，想要一颗糖吗？", "It's Halloween. Would you like a treat?");
            sub.AutoSize = false; sub.Bounds = new Rectangle(24, 58, w - 48, 24);
            sub.ForeColor = Color.FromArgb(230, 224, 240);
            Controls.Add(sub);

            int bw = (w - 48 - 12) / 2;
            btnCandy = MakeButton(T("给糖（打开爱发电主页）", "Give a treat (open Afdian page)"), 24, 100, bw, 34);
            btnCandy.ForeColor = Color.FromArgb(50, 30, 15);
            btnCandy.BackColor = Color.FromArgb(255, 190, 80);
            btnCandy.Click += delegate { ConfirmAndOpen(sponsorUrl, T("将打开作者的爱发电主页，是否继续？", "This will open the author's Afdian page. Continue?")); };
            Controls.Add(btnCandy);

            btnTrick = MakeButton(T("不给糖", "No treat"), 36 + bw, 100, bw, 34);
            btnTrick.BackColor = Color.FromArgb(90, 62, 120);
            btnTrick.ForeColor = Color.White;
            btnTrick.Click += delegate { BeginTrick(); };
            Controls.Add(btnTrick);

            lblDisclaimer = new Label();
            lblDisclaimer.AutoSize = false;
            lblDisclaimer.Bounds = new Rectangle(24, 144, w - 48, 58);
            lblDisclaimer.ForeColor = Color.FromArgb(255, 220, 175);
            lblDisclaimer.Text = "";
            Controls.Add(lblDisclaimer);

            int contW = english ? 250 : 210;
            btnContinue = MakeButton(T("继续（打开随机网站）", "Continue (open random site)"), w - 24 - contW, 212, contW, 34);
            btnContinue.Enabled = false;
            btnContinue.Visible = false;
            btnContinue.Click += delegate
            {
                if (!openReady || whitelist.Count == 0) return;
                string url = whitelist[rng.Next(whitelist.Count)];
                ConfirmAndOpen(url, T("这是一个随机网站，如有不良内容与该软件无关。确认打开吗？", "This is a random external site. If it contains inappropriate content it is unrelated to this software. Open it?"));
            };
            Controls.Add(btnContinue);

            chkDismiss = new CheckBox();
            chkDismiss.Text = T("今日不再提醒", "Don't remind me again today");
            chkDismiss.AutoSize = false;
            chkDismiss.Bounds = new Rectangle(24, 218, english ? 270 : 220, 24);
            chkDismiss.ForeColor = Color.FromArgb(220, 212, 235);
            chkDismiss.BackColor = Color.Transparent;
            chkDismiss.CheckedChanged += delegate { if (chkDismiss.Checked && onDismissToday != null) onDismissToday(); };
            Controls.Add(chkDismiss);

            waitTimer = new Timer();
            waitTimer.Interval = 1000;
            waitTimer.Tick += delegate
            {
                remaining--;
                if (remaining > 0)
                {
                    lblDisclaimer.Text = T("这是一个随机的网站，如有不良内容与该软件无关。", "This is a random external site. If it contains inappropriate content it is unrelated to this software.") + " (" + remaining + ")";
                }
                else
                {
                    waitTimer.Stop();
                    if (whitelist.Count == 0)
                    {
                        lblDisclaimer.Text = T("未配置随机网站白名单，已取消打开。", "No whitelisted random website is configured; opening cancelled.");
                    }
                    else
                    {
                        openReady = true;
                        btnContinue.Enabled = true;
                        btnContinue.Visible = true;
                        lblDisclaimer.Text = T("这是一个随机的网站，如有不良内容与该软件无关。", "This is a random external site. If it contains inappropriate content it is unrelated to this software.");
                    }
                }
            };
        }

        private Button MakeButton(string text, int x, int y, int w, int h)
        {
            Button b = new Button();
            b.Text = text; b.Bounds = new Rectangle(x, y, w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderColor = Color.FromArgb(130, 105, 165);
            b.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            b.UseVisualStyleBackColor = false;
            return b;
        }

        private void BeginTrick()
        {
            btnTrick.Enabled = false;
            btnCandy.Enabled = false;
            remaining = 5;
            lblDisclaimer.Text = T("这是一个随机的网站，如有不良内容与该软件无关。", "This is a random external site. If it contains inappropriate content it is unrelated to this software.") + " (5)";
            waitTimer.Start();
        }

        private void ConfirmAndOpen(string url, string question)
        {
            if (string.IsNullOrEmpty(url)) return;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u) || (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps))
            {
                MessageBox.Show(this, T("链接无效，已取消打开。", "Invalid link; opening cancelled."), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                if (openUrl != null) openUrl(u.AbsoluteUri);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            waitTimer.Stop(); waitTimer.Dispose();
            base.OnFormClosed(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(28, 255, 176, 58)))
            {
                e.Graphics.FillEllipse(b, ClientSize.Width - 78, 14, 44, 40);
                e.Graphics.FillEllipse(b, ClientSize.Width - 66, 10, 20, 20);
            }
            using (Pen p = new Pen(Color.FromArgb(28, 0, 0, 0), 1.5f))
                e.Graphics.DrawEllipse(p, ClientSize.Width - 78, 14, 44, 40);
        }
    }

    public sealed class FestivalCardForm : Form
    {
        private readonly FestivalKind kind;
        private readonly bool english;
        private FestivalCardForm(FestivalKind k, bool isEnglish)
        {
            kind = k; english = isEnglish;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(390, 230);
            BackColor = k == FestivalKind.MidAutumn ? Color.FromArgb(32, 48, 108) : (k == FestivalKind.AprilFools ? Color.FromArgb(88, 34, 105) : Color.FromArgb(150, 32, 38));
            ForeColor = Color.White;
            Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            Text = FestivalText.Name(k, english) + " · " + FestivalText.T("祝福卡", "Greeting card", english);
            Label head = new Label();
            head.Text = FestivalText.Name(k, english);
            head.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold, GraphicsUnit.Point);
            head.ForeColor = Color.FromArgb(255, 224, 140);
            head.AutoSize = false; head.Bounds = new Rectangle(30, 28, 330, 34);
            head.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(head);
            Label body = new Label();
            body.Text = FestivalText.Blessing(k, english);
            body.Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            body.ForeColor = Color.White;
            body.AutoSize = false; body.Bounds = new Rectangle(34, 82, 322, 72);
            body.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(body);
            Button close = new Button();
            close.Text = FestivalText.T("关闭", "Close", english);
            close.Bounds = new Rectangle(145, 176, 100, 32);
            close.FlatStyle = FlatStyle.Flat;
            close.FlatAppearance.BorderColor = Color.FromArgb(180, 255, 225, 150);
            close.BackColor = Color.FromArgb(255, 190, 80);
            close.ForeColor = Color.FromArgb(45, 30, 20);
            close.UseVisualStyleBackColor = false;
            close.Click += delegate { Close(); };
            Controls.Add(close);
            this.Click += delegate { Close(); };
            head.Click += delegate { Close(); };
            body.Click += delegate { Close(); };
        }

        public static void ShowCard(IWin32Window owner, FestivalKind kind, bool english)
        {
            FestivalCardForm f = new FestivalCardForm(kind, english);
            Form ownerForm = owner as Form;
            if (ownerForm != null && ownerForm.Visible) f.Show(ownerForm); else f.Show();
        }
    }

    // Shared bilingual festival settings window. It edits a copy; callers persist Result on OK.
    public sealed class FestivalSettingsForm : Form
    {
        private readonly bool english;
        private readonly FestivalOptions source;
        private readonly CheckBox chkMaster;
        private readonly CheckBox[] chkItems = new CheckBox[6];
        private readonly CheckBox chkReduce;
        private readonly CheckBox chkMidSingle;
        private readonly NumericUpDown numNatDay;
        private readonly TextBox txtWhite;
        private FestivalOptions result;

        public FestivalOptions Result { get { return result ?? source.Clone(); } }
        private string T(string zh, string en) { return english ? en : zh; }

        public FestivalSettingsForm(FestivalOptions options, bool isEnglish)
        {
            source = (options ?? new FestivalOptions()).Clone();
            english = isEnglish;
            Text = T("MemOpt · 节日彩蛋", "MemOpt · Festival surprises");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            int w = english ? 740 : 640;
            ClientSize = new Size(w, 680);
            BackColor = Color.FromArgb(247, 249, 253);
            ForeColor = Color.FromArgb(29, 43, 69);
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);

            Label title = new Label();
            title.Text = T("节日彩蛋", "Festival surprises");
            title.Font = new Font("Microsoft YaHei UI", 16f, FontStyle.Bold, GraphicsUnit.Point);
            title.Bounds = new Rectangle(24, 14, w - 48, 36); title.AutoSize = false;
            Controls.Add(title);
            Label sub = new Label();
            sub.Text = T("根据本地日期自动切换节日主题与装饰；不会修改系统设置或伪造系统告警。", "Local-date themed visuals; system settings and warnings are never modified.");
            sub.ForeColor = Color.FromArgb(100, 116, 142);
            sub.Bounds = new Rectangle(25, 52, w - 50, 24); sub.AutoSize = false;
            Controls.Add(sub);

            chkMaster = AddCheck(T("启用节日彩蛋（总开关）", "Enable festival surprises (master switch)"), 28, 86, w - 56);
            chkMaster.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
            chkMaster.Checked = source.MasterSwitch;

            AddSection(T("单个节日开关", "Individual holidays"), 28, 124);
            string[] zh = new string[] { "圣诞节", "万圣节", "春节", "愚人节", "国庆节", "中秋节" };
            string[] en = new string[] { "Christmas", "Halloween", "Spring Festival", "April Fools' Day", "National Day", "Mid-Autumn Festival" };
            bool[] vals = new bool[] { source.Christmas, source.Halloween, source.SpringFestival, source.AprilFools, source.NationalDay, source.MidAutumn };
            for (int i = 0; i < 6; i++)
            {
                int col = i % 2; int row = i / 2;
                int colW = (w - 84 - 20) / 2;
                chkItems[i] = AddCheck(T(zh[i], en[i]), 42 + col * (colW + 20), 158 + row * 34, colW);
                chkItems[i].Checked = vals[i];
            }

            chkReduce = AddCheck(T("减少动画（关闭粒子/动画，只保留静态主题）", "Reduce motion (no particles/animation, static theme only)"), 28, 264, w - 56);
            chkReduce.Checked = source.ReduceMotion;

            AddSection(T("高级选项", "Advanced options"), 28, 302);
            Label nl = MakeLabel(T("国庆结束日（10 月的哪一天）", "National Day end day (day in October)"), 42, 336, 400, 24);
            Controls.Add(nl);
            numNatDay = new NumericUpDown();
            numNatDay.Bounds = new Rectangle(w - 190, 332, 64, 26);
            numNatDay.Minimum = 1; numNatDay.Maximum = 31; numNatDay.Value = Math.Max(1, Math.Min(31, source.NationalEndDay));
            Controls.Add(numNatDay);
            Label nd = MakeLabel(T("日", "day"), w - 118, 336, 70, 24); Controls.Add(nd);

            chkMidSingle = AddCheck(T("中秋节仅农历八月十五当天（关闭则农历八月十四至十六）", "Mid-Autumn only on lunar Aug 15 (off: lunar Aug 14-16)"), 42, 372, w - 84);
            chkMidSingle.Checked = source.MidAutumnSingleDay;

            Label wl = MakeLabel(T("不给糖随机网站白名单（完整 http/https 地址，分号或换行分隔；默认空）", "Halloween random-site whitelist (full http/https URLs, semicolon/newline separated; empty by default)"), 42, 408, w - 84, 44);
            Controls.Add(wl);
            txtWhite = new TextBox();
            txtWhite.Bounds = new Rectangle(42, 458, w - 84, 82);
            txtWhite.Multiline = true; txtWhite.ScrollBars = ScrollBars.Vertical;
            txtWhite.Text = source.HalloweenWhitelist ?? "";
            Controls.Add(txtWhite);
            Label tip = MakeLabel(T("安全说明：外链不会自动打开，必须经过至少 5 秒提示和用户确认；无效或非白名单地址会被拒绝。", "Safety: links never open automatically and require a 5-second notice plus confirmation; invalid/non-whitelisted URLs are rejected."), 42, 550, w - 84, 54);
            tip.ForeColor = Color.FromArgb(140, 72, 56);
            Controls.Add(tip);

            Button cancel = new Button();
            cancel.Text = T("取消", "Cancel"); cancel.Bounds = new Rectangle(w - 236, 628, 100, 34);
            cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel);
            Button ok = new Button();
            ok.Text = T("应用", "Apply"); ok.Bounds = new Rectangle(w - 124, 628, 100, 34);
            ok.Click += delegate { Apply(); }; Controls.Add(ok);
            AcceptButton = ok; CancelButton = cancel;
        }

        private Label MakeLabel(string text, int x, int y, int w, int h)
        {
            Label l = new Label(); l.Text = text; l.AutoSize = false; l.Bounds = new Rectangle(x, y, w, h);
            l.ForeColor = Color.FromArgb(75, 91, 115); l.Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            return l;
        }

        private void AddSection(string text, int x, int y)
        {
            Label l = MakeLabel(text, x, y, ClientSize.Width - 56, 26);
            l.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
            l.ForeColor = Color.FromArgb(29, 43, 69);
            Controls.Add(l);
        }

        private CheckBox AddCheck(string text, int x, int y, int w)
        {
            CheckBox c = new CheckBox();
            c.Text = text; c.AutoSize = false; c.Bounds = new Rectangle(x, y, w, 24);
            c.UseVisualStyleBackColor = false; c.BackColor = Color.Transparent;
            Controls.Add(c);
            return c;
        }

        private void Apply()
        {
            FestivalOptions o = source.Clone();
            o.MasterSwitch = chkMaster.Checked;
            o.Christmas = chkItems[0].Checked; o.Halloween = chkItems[1].Checked; o.SpringFestival = chkItems[2].Checked;
            o.AprilFools = chkItems[3].Checked; o.NationalDay = chkItems[4].Checked; o.MidAutumn = chkItems[5].Checked;
            o.ReduceMotion = chkReduce.Checked;
            o.NationalEndDay = (int)numNatDay.Value;
            o.MidAutumnSingleDay = chkMidSingle.Checked;
            List<string> good = FestivalConfig.ParseWhitelist(txtWhite.Text);
            string raw = txtWhite.Text ?? "";
            string[] tokens = raw.Split(new char[] { ';', ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool hadInvalid = false;
            foreach (string tk in tokens)
            {
                Uri u;
                if (!Uri.TryCreate(tk.Trim(), UriKind.Absolute, out u) || (u.Scheme != Uri.UriSchemeHttp && u.Scheme != Uri.UriSchemeHttps)) hadInvalid = true;
            }
            if (hadInvalid && !english)
                MessageBox.Show(this, "已忽略不是完整 http/https 地址的白名单项。", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            o.HalloweenWhitelist = string.Join(";", good.ToArray());
            result = o;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
