using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

namespace MemOpt
{
    // 趋势图：横轴时间，纵轴内存使用率 0-100%，用折线呈现每次优化前的占用情况。
    internal sealed class HistoryChart : Control
    {
        private List<HistoryEntry> data = new List<HistoryEntry>();
        private int rangeDays = 1;
        private ThemePalette palette = ThemePalette.Get(UiTheme.Light, false);

        public HistoryChart()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Microsoft YaHei UI", 8F, FontStyle.Regular, GraphicsUnit.Point);
        }

        public ThemePalette Palette
        {
            get { return palette; }
            set { palette = value; Invalidate(); }
        }

        public void SetData(List<HistoryEntry> entries, int days)
        {
            // 趋势图与汇总只统计成功优化，失败记录仅在下方列表与 CSV 中保留，避免拉低/扭曲趋势。
            data = new List<HistoryEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.IsNullOrEmpty(entries[i].Error)) data.Add(entries[i]);
            }
            rangeDays = days;
            data.Sort(delegate(HistoryEntry a, HistoryEntry b) { return a.TimeUtc.CompareTo(b.TimeUtc); });
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaintBackground(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = UiScale.Factor;
            RectangleF card = new RectangleF(0.5f * u, 0.5f * u, Width - 1f * u, Height - 1f * u);
            using (SolidBrush b = new SolidBrush(palette.CardGlassFill))
                DrawUtil.FillRound(g, b, card, 18f * u);
            using (Pen p = new Pen(palette.CardBorder, 1f * u))
                DrawUtil.DrawRound(g, p, card, 18f * u);
            RectangleF plot = new RectangleF(52f * u, 34f * u, Width - 76f * u, Height - 66f * u);
            using (SolidBrush tb = new SolidBrush(palette.TextSecondary))
            {
                g.DrawString(Loc.T("内存使用率趋势（优化前 %）"), Font, tb, 18f * u, 12f * u);
            }
            using (Pen grid = new Pen(palette.Divider, 1f * u))
            using (SolidBrush tb = new SolidBrush(palette.TextMuted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                for (int i = 0; i <= 4; i++)
                {
                    float y = plot.Top + plot.Height * i / 4f;
                    g.DrawLine(grid, plot.Left, y, plot.Right, y);
                    string label = (100 - i * 25).ToString(CultureInfo.InvariantCulture) + "%";
                    g.DrawString(label, Font, tb, new RectangleF(4f * u, y - 9f * u, 42f * u, 18f * u), sf);
                }
            }
            if (data.Count == 0)
            {
                using (SolidBrush tb = new SolidBrush(palette.TextMuted))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(Loc.T("该时间范围内暂无优化记录"), Font, tb, plot, sf);
                }
                return;
            }
            DateTime now = DateTime.UtcNow;
            DateTime start = now.AddDays(-rangeDays);
            double span = Math.Max(1.0, (now - start).TotalSeconds);
            PointF[] points = new PointF[data.Count];
            for (int i = 0; i < data.Count; i++)
            {
                double t = (data[i].TimeUtc - start).TotalSeconds;
                if (t < 0) t = 0;
                float x = plot.Left + (float)(plot.Width * (t / span));
                double pct = Math.Max(0, Math.Min(100, data[i].UsedPercentBefore));
                float y = plot.Bottom - (float)(plot.Height * (pct / 100.0));
                points[i] = new PointF(x, y);
            }
            if (points.Length >= 2)
            {
                using (Pen line = new Pen(palette.Accent, 2f * u))
                {
                    line.LineJoin = LineJoin.Round;
                    g.DrawLines(line, points);
                }
            }
            using (SolidBrush dot = new SolidBrush(palette.Accent))
            {
                for (int i = 0; i < points.Length; i++)
                    g.FillEllipse(dot, points[i].X - 2.5f * u, points[i].Y - 2.5f * u, 5f * u, 5f * u);
            }
            using (Pen axis = new Pen(palette.Divider, 1f * u))
                g.DrawLine(axis, plot.Left, plot.Bottom, plot.Right, plot.Bottom);
            using (SolidBrush tb = new SolidBrush(palette.TextMuted))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                string fmt = rangeDays <= 1 ? "HH:mm" : "MM-dd";
                g.DrawString(start.ToLocalTime().ToString(fmt), Font, tb, plot.Left, plot.Bottom + 6f * u, sf);
                g.DrawString(now.ToLocalTime().ToString(fmt), Font, tb, plot.Right, plot.Bottom + 6f * u, sf);
            }
        }
    }

    internal sealed class HistoryForm : Form
    {
        private readonly TrayAppContext ctx;
        private readonly ThemePalette pal;
        private readonly SoftButton btn24, btn7, btn30;
        private readonly HistoryChart chart;
        private readonly Label lblSummary;
        private readonly ListView list;
        private readonly Label title;
        private readonly SoftButton btnExport, btnClear, btnRefresh, btnClose;
        private bool englishLayout;
        private List<HistoryEntry> entries = new List<HistoryEntry>();
        private List<HistoryEntry> filtered = new List<HistoryEntry>();
        private int rangeDays = 1;

        public HistoryForm(TrayAppContext context)
        {
            ctx = context;
            pal = ThemePalette.ForSettings(ctx.Settings);
            Text = "MemOpt · 优化历史";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = pal.BackgroundBottom;
            ForeColor = pal.TextPrimary;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            try { Icon = AppIcon.Get(); } catch { }

            title = MakeLabel("优化历史与趋势", 24, 16, 320, 30, 15F, FontStyle.Bold);
            btn24 = MakeRangeButton("24 小时", 24, 52, 1);
            btn7 = MakeRangeButton("7 天", 112, 52, 7);
            btn30 = MakeRangeButton("30 天", 200, 52, 30);

            chart = new HistoryChart();
            chart.Palette = pal;
            chart.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(chart);

            lblSummary = MakeLabel("", 24, 308, 632, 22, 8.5F, FontStyle.Regular);
            lblSummary.ForeColor = pal.TextSecondary;

            list = new ListView();
            list.View = View.Details;
            list.FullRowSelect = true;
            list.HideSelection = false;
            list.BackColor = pal.CardFillAlt;
            list.ForeColor = pal.TextPrimary;
            list.BorderStyle = BorderStyle.FixedSingle;
            list.Font = ScaledFont(8.5F);
            list.Columns.Add("时间", UiScale.S(126));
            list.Columns.Add("触发", UiScale.S(78));
            list.Columns.Add("释放", UiScale.S(82));
            list.Columns.Add("处理", UiScale.S(44));
            list.Columns.Add("失败", UiScale.S(42));
            list.Columns.Add("耗时", UiScale.S(58));
            list.Columns.Add("占用前", UiScale.S(54));
            list.Columns.Add("备注", UiScale.S(110));
            Controls.Add(list);

            btnExport = MakeButton("导出 CSV", 24, 512, 104);
            btnExport.Click += delegate { ExportCsv(); };
            btnClear = MakeButton("清空记录", 136, 512, 104);
            btnClear.Click += delegate
            {
                if (MessageBox.Show(this, Loc.T("确定清空全部优化历史记录吗？此操作不可撤销。"), Loc.T("清空历史"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    HistoryStore.Clear();
                    ReloadHistory();
                }
            };
            btnRefresh = MakeButton("刷新", 248, 512, 80);
            btnRefresh.Click += delegate { ReloadHistory(); };
            btnClose = MakeButton("关闭", 552, 512, 104);
            btnClose.Click += delegate { Close(); };
            Controls.Add(btnExport);
            Controls.Add(btnClear);
            Controls.Add(btnRefresh);
            Controls.Add(btnClose);

            ApplyLayout();
            ReloadHistory();
            RefreshLanguage();
        }

        private void ApplyLayout()
        {
            bool en = Loc.English;
            englishLayout = en;
            int w = en ? 880 : 680;
            int h = en ? 580 : 560;
            int inner = w - 48;
            ClientSize = Sz(w, h);
            title.Size = Sz(inner, 30);
            chart.Location = P(24, 92);
            chart.Size = Sz(inner, 210);
            lblSummary.Location = P(24, 308);
            lblSummary.Size = Sz(inner, 22);
            list.Location = P(24, 336);
            list.Size = Sz(inner, en ? 184 : 164);
            int bottom = h - 48;
            btnExport.Location = P(24, bottom);
            btnExport.Size = Sz(en ? 118 : 104, 34);
            btnClear.Location = P(en ? 150 : 136, bottom);
            btnClear.Size = Sz(en ? 124 : 104, 34);
            btnRefresh.Location = P(en ? 282 : 248, bottom);
            btnRefresh.Size = Sz(en ? 100 : 80, 34);
            btnClose.Location = P(w - 24 - (en ? 110 : 104), bottom);
            btnClose.Size = Sz(en ? 110 : 104, 34);
            if (list.Columns.Count >= 8)
            {
                int[] widths = en
                    ? new int[] { 140, 100, 92, 74, 56, 84, 110, Math.Max(120, inner - 656) }
                    : new int[] { 126, 78, 82, 44, 42, 58, 54, 110 };
                for (int i = 0; i < 8; i++) list.Columns[i].Width = UiScale.S(widths[i]);
            }
        }

        // 多语言切换后刷新本窗口：标题、范围按钮、表头、摘要与列表行。
        public void RefreshLanguage()
        {
            if (IsDisposed) return;
            if (englishLayout != Loc.English)
            {
                ApplyLayout();
                Text = Loc.T("MemOpt · 优化历史");
            }
            Loc.Apply(this);
            Text = Loc.T("MemOpt · 优化历史");
            if (list != null && list.Columns.Count >= 8)
            {
                list.Columns[0].Text = Loc.T("时间");
                list.Columns[1].Text = Loc.T("触发");
                list.Columns[2].Text = Loc.T("释放");
                list.Columns[3].Text = Loc.T("处理");
                list.Columns[4].Text = Loc.T("失败");
                list.Columns[5].Text = Loc.T("耗时");
                list.Columns[6].Text = Loc.T("占用前");
                list.Columns[7].Text = Loc.T("备注");
            }
            if (chart != null) chart.Invalidate();
            ApplyFilter();
            Invalidate(true);
        }

        private static Point P(float x, float y) { return new Point(UiScale.S(x), UiScale.S(y)); }
        private static Size Sz(float w, float h) { return new Size(UiScale.S(w), UiScale.S(h)); }
        private static Font ScaledFont(float size, FontStyle style)
        {
            return new Font("Microsoft YaHei UI", size, style, GraphicsUnit.Point);
        }
        private static Font ScaledFont(float size) { return ScaledFont(size, FontStyle.Regular); }

        private Label MakeLabel(string text, float x, float y, float w, float h, float size, FontStyle style)
        {
            Label l = new Label();
            l.Text = text;
            l.Location = P(x, y);
            l.Size = Sz(w, h);
            l.BackColor = Color.Transparent;
            l.ForeColor = pal.TextPrimary;
            l.Font = ScaledFont(size, style);
            l.TextAlign = ContentAlignment.MiddleLeft;
            l.UseMnemonic = false;
            Controls.Add(l);
            return l;
        }

        private SoftButton MakeButton(string text, float x, float y, float w)
        {
            SoftButton b = new SoftButton();
            b.Text = text;
            b.Kind = SoftButtonKind.Secondary;
            b.Palette = pal;
            b.Location = P(x, y);
            b.Size = Sz(w, 34);
            b.BackColor = Color.Transparent;
            return b;
        }

        private SoftButton MakeRangeButton(string text, float x, float y, int days)
        {
            SoftButton b = MakeButton(text, x, y, 80);
            b.Click += delegate
            {
                rangeDays = days;
                ApplyFilter();
            };
            Controls.Add(b);
            return b;
        }

        public void ReloadHistory()
        {
            entries = HistoryStore.Load();
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            DateTime cutoff = DateTime.Now.AddDays(-rangeDays);
            filtered = new List<HistoryEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].LocalTime >= cutoff) filtered.Add(entries[i]);
            }
            filtered.Sort(delegate(HistoryEntry a, HistoryEntry b) { return b.TimeUtc.CompareTo(a.TimeUtc); });
            btn24.Kind = rangeDays == 1 ? SoftButtonKind.Primary : SoftButtonKind.Secondary;
            btn7.Kind = rangeDays == 7 ? SoftButtonKind.Primary : SoftButtonKind.Secondary;
            btn30.Kind = rangeDays == 30 ? SoftButtonKind.Primary : SoftButtonKind.Secondary;
            chart.Palette = pal;
            chart.SetData(filtered, rangeDays);

            long total = 0;
            double duration = 0;
            int ok = 0;
            for (int i = 0; i < filtered.Count; i++)
            {
                if (!string.IsNullOrEmpty(filtered[i].Error)) continue;
                total += filtered[i].FreedBytes;
                duration += filtered[i].DurationMs;
                ok++;
            }
            lblSummary.Text = Loc.Fmt("{0} · 共 {1} 次 · 成功 {2} 次 · 累计释放 {3} · 平均耗时 {4:0} ms",
                Loc.T(rangeDays == 1 ? "最近 24 小时" : (rangeDays == 7 ? "最近 7 天" : "最近 30 天")),
                filtered.Count, ok, MemoryOptimizer.FormatSize(total), ok == 0 ? 0 : duration / ok);

            list.BeginUpdate();
            list.Items.Clear();
            for (int i = 0; i < filtered.Count && i < 500; i++)
            {
                HistoryEntry e2 = filtered[i];
                ListViewItem item = new ListViewItem(e2.LocalTime.ToString("MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
                item.SubItems.Add(Loc.T(HistoryEntry.TriggerLabel(e2.Trigger)));
                item.SubItems.Add(MemoryOptimizer.FormatSize(e2.FreedBytes));
                item.SubItems.Add(e2.ProcessCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(e2.FailedCount.ToString(CultureInfo.InvariantCulture));
                item.SubItems.Add(e2.DurationMs.ToString("0", CultureInfo.InvariantCulture) + " ms");
                item.SubItems.Add(e2.UsedPercentBefore.ToString("0.0", CultureInfo.InvariantCulture) + "%");
                item.SubItems.Add(string.IsNullOrEmpty(e2.Error) ? "" : Loc.T("失败：") + Loc.Reason(e2.Error));
                item.UseItemStyleForSubItems = true;
                list.Items.Add(item);
            }
            list.EndUpdate();
        }

        private void ExportCsv()
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Title = Loc.T("导出优化历史");
                dlg.Filter = Loc.T("CSV 文件 (*.csv)|*.csv");
                dlg.FileName = "MemOpt-history-" + DateTime.Now.ToString("yyyyMMdd-HHmm") + ".csv";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    HistoryStore.ExportCsv(dlg.FileName, filtered);
                    MessageBox.Show(this, Loc.T("已导出 ") + filtered.Count + Loc.T(" 条记录到：\n") + dlg.FileName, Loc.T("导出成功"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Loc.T("导出失败：") + ex.Message, Loc.T("导出失败"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}
