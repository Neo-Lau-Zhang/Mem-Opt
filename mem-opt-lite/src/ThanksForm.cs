// Lite 版鸣谢榜单：读取爱发电公开赞助者名单，并合并 exe 同目录的 鸣谢名单.txt。
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MemOptLite
{
    internal sealed class LiteThanksForm : Form
    {
        private readonly float scale;
        private readonly string localFile;
        private readonly Label lblTitle;
        private readonly Label lblSub;
        private readonly Label lblHeading;
        private readonly Label lblCount;
        private readonly Label lblStatus;
        private readonly Label lblFooter;
        private readonly FlowLayoutPanel pnlNames;
        private readonly LiteButton btnOpen;
        private readonly LiteButton btnRefresh;
        private readonly LiteButton btnClose;
        private Rectangle cardRect;
        // 最近一次读取完成的结果；null 表示正在读取（或尚未开始）。
        private SponsorFetchResult result;
        private int requestId;

        public LiteThanksForm(MainForm owner)
        {
            localFile = Path.Combine(Application.StartupPath, SponsorDirectory.LocalListFileName);
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;

            Text = "";
            ClientSize = Sz(460, 500);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(241, 245, 253);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            DoubleBuffered = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true);
            try { Icon = AppIcon.Get(); } catch { }

            lblTitle = MakeLabel("", 24, 16, 412, 34, 16F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblSub = MakeLabel("", 26, 50, 408, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);
            lblSub.ForeColor = Color.FromArgb(107, 123, 149);

            lblHeading = MakeLabel("", 44, 96, 200, 22, 9.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblCount = MakeLabel("", 300, 96, 116, 22, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);
            lblCount.ForeColor = Color.FromArgb(107, 123, 149);

            pnlNames = new FlowLayoutPanel();
            pnlNames.Location = P(44, 126);
            pnlNames.Size = Sz(372, 236);
            pnlNames.AutoScroll = true;
            pnlNames.WrapContents = true;
            pnlNames.FlowDirection = FlowDirection.LeftToRight;
            pnlNames.Padding = new Padding(S(2));
            pnlNames.BackColor = Color.FromArgb(250, 252, 255);
            pnlNames.Visible = false;

            lblStatus = MakeLabel("", 44, 126, 372, 236, 9F, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblStatus.BackColor = Color.FromArgb(250, 252, 255);
            lblStatus.ForeColor = Color.FromArgb(107, 123, 149);

            btnOpen = MakeButton("", 24, 396, 160, 36, true);
            btnOpen.Click += delegate { OpenSponsorPage(); };
            btnRefresh = MakeButton("", 196, 396, 100, 36, false);
            btnRefresh.Click += delegate { BeginRefresh(); };
            btnClose = MakeButton("", 308, 396, 128, 36, false);
            btnClose.Click += delegate { Close(); };

            lblFooter = MakeLabel("", 24, 444, 412, 38, 8F, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblFooter.ForeColor = Color.FromArgb(107, 123, 149);

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSub, lblHeading, lblCount, lblStatus, pnlNames,
                btnOpen, btnRefresh, btnClose, lblFooter
            });
            AcceptButton = btnClose;
            CancelButton = btnClose;
            Shown += delegate { BeginRefresh(); };
            FormClosed += delegate
            {
                requestId++;
                LiteLoc.LanguageChanged -= OnLanguageChanged;
            };
            LiteLoc.LanguageChanged += OnLanguageChanged;
            ApplyLanguage();
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (!IsDisposed) ApplyLanguage();
        }

        // 按当前语言刷新文案与布局：中文 460 宽（原来尺寸），英文 600 宽以容纳更长的按钮和说明。
        public void ApplyLanguage()
        {
            bool en = LiteLoc.IsEnglish;
            SuspendLayout();

            Text = LiteLoc.T("thanks.title");
            lblTitle.Text = LiteLoc.T("thanks.heading");
            lblSub.Text = LiteLoc.T("thanks.subtitle");
            lblHeading.Text = LiteLoc.T("thanks.listHeading");
            btnOpen.Text = LiteLoc.T("thanks.open");
            btnRefresh.Text = LiteLoc.T("thanks.refresh");
            btnClose.Text = LiteLoc.T("thanks.close");

            if (en)
            {
                lblTitle.Bounds = R(24, 16, 552, 34);
                lblSub.Bounds = R(26, 50, 548, 20);
                lblHeading.Bounds = R(44, 96, 300, 22);
                lblCount.Bounds = R(380, 96, 160, 22);
                pnlNames.Bounds = R(44, 126, 512, 236);
                lblStatus.Bounds = R(44, 126, 512, 236);
                btnOpen.Bounds = R(24, 396, 180, 36);
                btnRefresh.Bounds = R(344, 396, 100, 36);
                btnClose.Bounds = R(456, 396, 120, 36);
                lblFooter.Bounds = R(24, 444, 552, 38);
                cardRect = R(24, 80, 552, 300);
                ClientSize = Sz(600, 500);
            }
            else
            {
                lblTitle.Bounds = R(24, 16, 412, 34);
                lblSub.Bounds = R(26, 50, 408, 20);
                lblHeading.Bounds = R(44, 96, 200, 22);
                lblCount.Bounds = R(300, 96, 116, 22);
                pnlNames.Bounds = R(44, 126, 372, 236);
                lblStatus.Bounds = R(44, 126, 372, 236);
                btnOpen.Bounds = R(24, 396, 160, 36);
                btnRefresh.Bounds = R(196, 396, 100, 36);
                btnClose.Bounds = R(308, 396, 128, 36);
                lblFooter.Bounds = R(24, 444, 412, 38);
                cardRect = R(24, 80, 412, 300);
                ClientSize = Sz(460, 500);
            }

            ResumeLayout(false);
            // 重新应用当前状态（读取中 / 空名单 / 昵称列表）对应的文案。
            ApplyResultTexts();
            KeepOnScreen();
            Invalidate(true);
        }

        // 语言变化时弹窗可能已打开：保持完整可见。
        private void KeepOnScreen()
        {
            if (!Visible || WindowState != FormWindowState.Normal) return;
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int x = Left;
            int y = Top;
            if (Right > wa.Right) x = wa.Right - Width;
            if (x < wa.Left) x = wa.Left;
            if (Bottom > wa.Bottom) y = wa.Bottom - Height;
            if (y < wa.Top) y = wa.Top;
            if (x != Left || y != Top) Location = new Point(x, y);
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, ContentAlignment align)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Location = P(x, y);
            l.Size = Sz(w, h);
            l.BackColor = Color.Transparent;
            l.ForeColor = Color.FromArgb(29, 43, 69);
            l.Font = new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
            l.TextAlign = align;
            l.UseMnemonic = false;
            return l;
        }

        private LiteButton MakeButton(string text, int x, int y, int w, int h, bool primary)
        {
            LiteButton b = new LiteButton();
            b.Text = text;
            b.Location = P(x, y);
            b.Size = Sz(w, h);
            b.BackColor = BackColor;
            b.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            if (primary)
            {
                b.FillColor = Color.FromArgb(79, 112, 214);
                b.HoverColor = Color.FromArgb(66, 95, 196);
                b.PressedColor = Color.FromArgb(55, 82, 178);
                b.ForeColor = Color.White;
            }
            else
            {
                b.FillColor = Color.FromArgb(233, 239, 250);
                b.HoverColor = Color.FromArgb(221, 231, 247);
                b.PressedColor = Color.FromArgb(208, 221, 243);
                b.ForeColor = Color.FromArgb(29, 43, 69);
            }
            return b;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (LinearGradientBrush bg = new LinearGradientBrush(ClientRectangle,
                Color.FromArgb(236, 243, 252), Color.FromArgb(247, 241, 251), 90f))
                g.FillRectangle(bg, ClientRectangle);
            if (cardRect.Width > 0 && cardRect.Height > 0) DrawCard(g, cardRect);
            base.OnPaint(e);
        }

        private void DrawCard(Graphics g, Rectangle r)
        {
            RectangleF shadow = new RectangleF(r.X, r.Y + S(2), r.Width, r.Height);
            using (GraphicsPath sp = LiteDraw.RoundRect(shadow, S(14)))
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(18, 60, 92, 150)))
                g.FillPath(sb, sp);
            using (GraphicsPath p = LiteDraw.RoundRect(r, S(14)))
            using (SolidBrush b = new SolidBrush(Color.FromArgb(250, 252, 255)))
                g.FillPath(b, p);
            using (GraphicsPath p = LiteDraw.RoundRect(r, S(14)))
            using (Pen pen = new Pen(Color.FromArgb(219, 229, 244), Math.Max(1f, scale)))
                g.DrawPath(pen, p);
        }

        private void BeginRefresh()
        {
            int id = ++requestId;
            result = null;
            ApplyResultTexts();
            string fileForThread = localFile;
            ThreadPool.QueueUserWorkItem(delegate
            {
                SponsorFetchResult res = SponsorDirectory.Fetch(fileForThread);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (id == requestId) ShowResult(res);
                        });
                    }
                }
                catch { }
            });
        }

        private void ShowResult(SponsorFetchResult res)
        {
            if (IsDisposed) return;
            result = res;
            ApplyResultTexts();
        }

        // 根据最近一次结果（或读取中状态）刷新数量、空状态/错误说明、昵称标签和页脚。
        // 语言切换时重新调用，已显示的名单与计数会立即换成新语言。
        private void ApplyResultTexts()
        {
            SponsorFetchResult res = result;
            if (res == null)
            {
                btnRefresh.Enabled = false;
                lblCount.Text = "";
                lblFooter.Text = LiteLoc.T("thanks.footerOk");
                lblStatus.Visible = true;
                pnlNames.Visible = false;
                lblStatus.Text = LiteLoc.T("thanks.loading");
                return;
            }

            btnRefresh.Enabled = true;
            lblCount.Text = res.Names.Count == 1
                ? LiteLoc.T("thanks.countOne")
                : LiteLoc.F("thanks.count", res.Names.Count);

            // 昵称标签的最大宽度跟随面板宽度：中文 310，英文加宽面板可到 430。
            int maxChipWidth = LiteLoc.IsEnglish ? 430 : 310;
            pnlNames.SuspendLayout();
            pnlNames.Controls.Clear();
            if (res.Names.Count == 0)
            {
                lblStatus.Visible = true;
                pnlNames.Visible = false;
                lblStatus.Text = !res.NetworkOk
                    ? LiteLoc.T("thanks.netError")
                    : LiteLoc.T("thanks.empty");
            }
            else
            {
                for (int i = 0; i < res.Names.Count; i++)
                {
                    LiteThanksChip chip = new LiteThanksChip(res.Names[i], scale, maxChipWidth);
                    pnlNames.Controls.Add(chip);
                }
                pnlNames.Visible = true;
                lblStatus.Visible = false;
            }
            pnlNames.ResumeLayout();
            lblFooter.Text = res.NetworkOk
                ? LiteLoc.T("thanks.footerOk")
                : LiteLoc.T("thanks.footerOffline");
        }

        private static void OpenSponsorPage()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = SponsorDirectory.SponsorPage;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        private int S(int v) { return (int)Math.Round(v * scale); }
        private Point P(int x, int y) { return new Point(S(x), S(y)); }
        private Size Sz(int w, int h) { return new Size(S(w), S(h)); }
        private Rectangle R(int x, int y, int w, int h) { return new Rectangle(P(x, y), Sz(w, h)); }
    }

    internal sealed class LiteThanksChip : Control
    {
        private readonly string text;
        private readonly float scale;

        public LiteThanksChip(string text, float scale, int maxWidthLogical)
        {
            this.text = text ?? "";
            this.scale = scale;
            Text = this.text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.FromArgb(250, 252, 255);
            int textWidth = TextRenderer.MeasureText(this.text, Font).Width;
            int maxWidth = (int)Math.Round(maxWidthLogical * scale);
            if (textWidth > maxWidth) textWidth = maxWidth;
            Size = new Size(textWidth + (int)Math.Round(22 * scale), (int)Math.Round(28 * scale));
            Margin = new Padding((int)Math.Round(4 * scale));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = LiteDraw.RoundRect(r, r.Height / 2f))
            using (SolidBrush fill = new SolidBrush(Color.FromArgb(233, 239, 250)))
                g.FillPath(fill, path);
            using (GraphicsPath path = LiteDraw.RoundRect(r, r.Height / 2f))
            using (Pen border = new Pen(Color.FromArgb(211, 224, 244), Math.Max(1f, scale)))
                g.DrawPath(border, path);
            TextRenderer.DrawText(g, text, Font, ClientRectangle, Color.FromArgb(29, 43, 69),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
