// 鸣谢榜单：显示爱发电公开赞助者昵称，并合并 exe 同目录的本地鸣谢名单。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MemOpt
{
    internal sealed class ThanksForm : Form
    {
        private const string FontName = "Microsoft YaHei UI";

        private readonly ThemePalette pal;
        private Bitmap backdrop;
        private Size backdropSize;

        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblHeading;
        private Label lblCount;
        private Label lblStatus;
        private Label lblFooter;
        private FlowLayoutPanel pnlNames;
        private SoftButton btnOpen;
        private SoftButton btnRefresh;
        private SoftButton btnClose;

        private int requestId;
        private string localFile;
        private bool englishLayout;

        public ThanksForm(MainForm owner, ThemePalette palette)
        {
            pal = palette ?? ThemePalette.Get(UiTheme.Light, false);
            localFile = Path.Combine(Application.StartupPath, SponsorDirectory.LocalListFileName);

            Text = Loc.T("MemOpt · 鸣谢榜单");
            ClientSize = new Size(UiScale.S(460), UiScale.S(528));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = owner != null ? FormStartPosition.CenterParent : FormStartPosition.CenterScreen;
            Icon = AppIcon.Get();
            Font = UiDefaults.BaseFont;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);

            BuildUi();
            ApplyPalette();
            Shown += delegate { BeginRefresh(); };
            FormClosed += delegate { requestId++; };
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, float size, FontStyle style, ContentAlignment align)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Bounds = UiScale.Rect(x, y, w, h);
            l.BackColor = Color.Transparent;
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
            englishLayout = Loc.English;
            int w = englishLayout ? 580 : 460;
            int h = englishLayout ? 548 : 528;
            ClientSize = new Size(UiScale.S(w), UiScale.S(h));
            lblTitle = MakeLabel(Loc.T("鸣谢榜单"), 28, 18, w - 56, 30, 16F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblSubtitle = MakeLabel(Loc.T("感谢每一位支持 MemOpt 的朋友"), 29, 48, w - 58, 20, 8.5F, FontStyle.Regular, ContentAlignment.MiddleLeft);

            lblHeading = MakeLabel(Loc.T("爱发电公开名单"), 40, 98, w - 40 - 180, 22, 9.5F, FontStyle.Bold, ContentAlignment.MiddleLeft);
            lblCount = MakeLabel("", w - 40 - 140, 98, 140, 22, 8.5F, FontStyle.Regular, ContentAlignment.MiddleRight);

            pnlNames = new FlowLayoutPanel();
            pnlNames.Bounds = UiScale.Rect(40, 128, w - 80, englishLayout ? 286 : 270);
            pnlNames.AutoScroll = true;
            pnlNames.WrapContents = true;
            pnlNames.FlowDirection = FlowDirection.LeftToRight;
            pnlNames.Padding = new Padding(UiScale.S(2));
            pnlNames.TabStop = false;
            pnlNames.Visible = false;

            lblStatus = MakeLabel(Loc.T("正在读取爱发电公开名单…"), 40, 128, w - 80, englishLayout ? 286 : 270, 9F, FontStyle.Regular, ContentAlignment.MiddleCenter);
            lblStatus.Padding = new Padding(UiScale.S(12));

            int bottom = h - 94;
            btnOpen = MakeButton(Loc.T("打开爱发电主页"), 36, bottom, englishLayout ? 180 : 170, 40, SoftButtonKind.Primary);
            btnOpen.Click += delegate { OpenSponsorPage(); };
            btnRefresh = MakeButton(Loc.T("刷新"), englishLayout ? 228 : 216, bottom, englishLayout ? 110 : 100, 40, SoftButtonKind.Secondary);
            btnRefresh.Click += delegate { BeginRefresh(); };
            btnClose = MakeButton(Loc.T("关闭"), englishLayout ? w - 146 : 326, bottom, englishLayout ? 110 : 100, 40, SoftButtonKind.Secondary);
            btnClose.Click += delegate { Close(); };

            lblFooter = MakeLabel(Loc.T("昵称来自爱发电公开名单，并合并同目录 鸣谢名单.txt"), 24, h - 42, w - 48, 30, 8F, FontStyle.Regular, ContentAlignment.MiddleCenter);

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle, lblHeading, lblCount,
                lblStatus, pnlNames,
                btnOpen, btnRefresh, btnClose, lblFooter
            });
            AcceptButton = btnClose;
            CancelButton = btnClose;
        }

        private void ApplyPalette()
        {
            BackColor = pal.BackgroundTop;
            lblTitle.ForeColor = pal.TextPrimary;
            lblSubtitle.ForeColor = pal.TextSecondary;
            lblHeading.ForeColor = pal.TextPrimary;
            lblCount.ForeColor = pal.TextMuted;
            lblStatus.ForeColor = pal.TextSecondary;
            lblFooter.ForeColor = pal.TextMuted;
            lblStatus.BackColor = Opaque(pal.CardFill);
            pnlNames.BackColor = Opaque(pal.CardFill);
            SoftButton[] buttons = new SoftButton[] { btnOpen, btnRefresh, btnClose };
            for (int i = 0; i < buttons.Length; i++) buttons[i].Palette = pal;
            if (IsHandleCreated) NativeTheme.ApplyTitleBar(Handle, pal.Theme);
            Invalidate(true);
        }

        private static Color Opaque(Color c)
        {
            return Color.FromArgb(255, c.R, c.G, c.B);
        }

        private void EnsureBackdrop()
        {
            if (backdrop != null && backdropSize == ClientSize) return;
            if (backdrop != null) backdrop.Dispose();
            backdropSize = ClientSize;
            backdrop = SurfacePainter.BuildBackdrop(ClientSize, pal);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeTheme.ApplyTitleBar(Handle, pal.Theme);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (backdrop == null) EnsureBackdrop();
            Graphics g = e.Graphics;
            if (backdrop != null) g.DrawImageUnscaled(backdrop, 0, 0);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            SurfacePainter.DrawCard(g, UiScale.RectF(24f, 84f, (englishLayout ? 580 : 460) - 48f, englishLayout ? 342f : 334f), 18f * u, pal, false);
        }

        private void BeginRefresh()
        {
            int id = ++requestId;
            btnRefresh.Enabled = false;
            lblCount.Text = "";
            lblStatus.Text = Loc.T("正在读取爱发电公开名单…");
            lblStatus.ForeColor = pal.TextSecondary;
            lblStatus.BackColor = Opaque(pal.CardFill);
            lblStatus.Visible = true;
            pnlNames.Visible = false;
            string fileForThread = localFile;
            ThreadPool.QueueUserWorkItem(delegate
            {
                SponsorFetchResult result = SponsorDirectory.Fetch(fileForThread);
                try
                {
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((MethodInvoker)delegate
                        {
                            if (id == requestId) ShowResult(result);
                        });
                    }
                }
                catch { }
            });
        }

        private void ShowResult(SponsorFetchResult res)
        {
            if (IsDisposed) return;
            btnRefresh.Enabled = true;
            lblCount.Text = Loc.Fmt("共 {0} 位", res.Names.Count);
            pnlNames.SuspendLayout();
            pnlNames.Controls.Clear();
            if (res.Names.Count == 0)
            {
                lblStatus.Visible = true;
                pnlNames.Visible = false;
                if (!res.NetworkOk)
                {
                    lblStatus.Text = Loc.T("暂时无法连接爱发电") + "\r\n" + Loc.T("请检查网络后点击“刷新”重试。");
                }
                else
                {
                    lblStatus.Text = Loc.T("还没有赞助者，期待你的支持");
                }
                lblStatus.ForeColor = pal.TextSecondary;
            }
            else
            {
                for (int i = 0; i < res.Names.Count; i++)
                {
                    ThanksChip chip = new ThanksChip(res.Names[i], pal);
                    chip.Margin = new Padding(UiScale.S(4), UiScale.S(4), UiScale.S(4), UiScale.S(4));
                    pnlNames.Controls.Add(chip);
                }
                pnlNames.Visible = true;
                lblStatus.Visible = false;
            }
            pnlNames.ResumeLayout();
            if (res.NetworkOk)
            {
                lblFooter.Text = Loc.T("昵称来自爱发电公开名单，并合并同目录 鸣谢名单.txt");
            }
            else
            {
                lblFooter.Text = Loc.T("未能连接爱发电，当前仅显示本地 鸣谢名单.txt");
            }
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

        protected override void Dispose(bool disposing)
        {
            if (disposing && backdrop != null)
            {
                backdrop.Dispose();
                backdrop = null;
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class ThanksChip : Control
    {
        private const string FontName = "Microsoft YaHei UI";
        private readonly string text;
        private readonly ThemePalette pal;

        public ThanksChip(string text, ThemePalette palette)
        {
            this.text = text ?? "";
            pal = palette;
            Text = this.text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Font = new Font(FontName, 9F, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.FromArgb(255, pal.CardFill.R, pal.CardFill.G, pal.CardFill.B);
            int textWidth = TextRenderer.MeasureText(this.text, Font).Width;
            int maxTextWidth = UiScale.S(400);
            if (textWidth > maxTextWidth) textWidth = maxTextWidth;
            Size = new Size(textWidth + UiScale.S(24), UiScale.S(30));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(BackColor);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            float radius = r.Height / 2f;
            using (GraphicsPath path = new GraphicsPath())
            {
                float d = Math.Max(1f, radius * 2f);
                if (d > r.Width) d = r.Width;
                if (d > r.Height) d = r.Height;
                path.AddArc(r.X, r.Y, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using (SolidBrush fill = new SolidBrush(pal.SecondaryFill))
                    g.FillPath(fill, path);
                using (Pen border = new Pen(pal.SecondaryBorder, 1f * UiScale.Factor))
                    g.DrawPath(border, path);
            }
            TextRenderer.DrawText(g, text, Font, ClientRectangle, pal.TextPrimary,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
