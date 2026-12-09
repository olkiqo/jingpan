using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JingPan
{
    public class GroupHeader : Control
    {
        public string Sub;
        public Color DotColor = Theme.Accent;

        public GroupHeader()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Height = 38;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(DotColor))
                g.FillEllipse(b, 2, Height / 2 - 3, 6, 6);
            TextRenderer.DrawText(g, Text, Theme.FontSemibold,
                new Rectangle(16, 0, Width - 200, Height), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            if (!string.IsNullOrEmpty(Sub))
            {
                TextRenderer.DrawText(g, Sub, Theme.FontSmall,
                    new Rectangle(Width - 300, 0, 284, Height), Theme.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            }
        }
    }

    public class FindingRow : Control
    {
        private readonly RoundCheck _check;
        private bool _hover;
        private bool _linkHover;
        private bool _expanded;
        private Rectangle _linkRect;
        private Rectangle _chevronRect;

        public Finding Data;
        public const int CollapsedHeight = 78;
        public const int ExpandedHeight = 292;

        public bool CheckStateNow
        {
            get { return _check.Checked; }
        }

        public FindingRow()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Height = CollapsedHeight;
            _check = new RoundCheck();
            _check.Location = new Point(16, 29);
            _check.CheckedChanged += delegate
            {
                if (Data != null)
                {
                    Data.Selected = _check.Checked;
                    Invalidate();
                    if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
                }
            };
            Controls.Add(_check);
        }

        public event EventHandler SelectionChanged;
        public event EventHandler ExpandedChanged;

        public bool Expanded
        {
            get { return _expanded; }
            set
            {
                if (_expanded == value) return;
                _expanded = value;
                Height = _expanded ? ExpandedHeight : CollapsedHeight;
                Invalidate();
                if (ExpandedChanged != null) ExpandedChanged(this, EventArgs.Empty);
            }
        }

        public void SetFinding(Finding f)
        {
            Data = f;
            _check.Checked = f.Selected;
            _check.Invalidate();
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _linkHover = false; Cursor = Cursors.Default; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool lh = _expanded && _linkRect.Contains(e.Location);
            if (lh != _linkHover)
            {
                _linkHover = lh;
                Invalidate();
            }
            Cursor = lh ? Cursors.Hand : Cursors.Default;
            base.OnMouseMove(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (_expanded && _linkRect.Contains(e.Location))
                {
                    OpenLocation();
                    return;
                }
                if (!_check.Bounds.Contains(e.Location))
                {
                    Expanded = !Expanded;
                }
            }
            base.OnMouseDown(e);
        }

        private void OpenLocation()
        {
            try
            {
                if (Data == null) return;
                if (string.IsNullOrEmpty(Data.Path))
                {
                    Process.Start("ms-settings:defaultapps");
                }
                else if (System.IO.File.Exists(Data.Path))
                {
                    Process.Start("explorer.exe", "/select,\"" + Data.Path + "\"");
                }
                else if (System.IO.Directory.Exists(Data.Path))
                {
                    Process.Start("explorer.exe", "\"" + Data.Path + "\"");
                }
                else
                {
                    Process.Start("explorer.exe", "\"" + System.IO.Path.GetDirectoryName(Data.Path) + "\"");
                }
            }
            catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle full = new Rectangle(0, 0, Width - 1, Height - 1);
            if (_hover && !_expanded)
            {
                using (SolidBrush b = new SolidBrush(Theme.CardHover))
                    Theme.FillRound(g, b, full, 10);
            }
            if (_expanded)
            {
                using (SolidBrush b = new SolidBrush(Theme.Card))
                    Theme.FillRound(g, b, full, 10);
                using (Pen p = new Pen(Theme.Border))
                    Theme.DrawRound(g, p, full, 10);
            }

            if (Data == null) return;
            Color vc = Theme.VendorColor(Data.VendorKey);

            // Vendor badge
            Rectangle badge = new Rectangle(50, 20, 38, 38);
            using (SolidBrush b = new SolidBrush(Theme.Alpha(vc, 28)))
                Theme.FillRound(g, b, badge, 11);
            using (SolidBrush b = new SolidBrush(vc))
            {
                string s = Theme.VendorShort(Data.Vendor);
                Size sz = TextRenderer.MeasureText(s, Theme.FontSemibold);
                TextRenderer.DrawText(g, s, Theme.FontSemibold,
                    new Rectangle(badge.X, badge.Y + (badge.Height - sz.Height) / 2, badge.Width, sz.Height),
                    vc, TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            // Title and risk
            int titleX = 100;
            int titleMax = Width - titleX - 190;
            string title = Theme.Ellipsis(Data.Title, Theme.FontSemibold, titleMax - 70);
            int tw = TextRenderer.MeasureText(title, Theme.FontSemibold).Width;
            TextRenderer.DrawText(g, title, Theme.FontSemibold,
                new Rectangle(titleX, 13, titleMax, 22), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            DrawRiskBadge(g, titleX + tw + 10, 15);
            if (Data.RequiresAdmin)
            {
                int rw = TextRenderer.MeasureText(Data.RiskLabel, Theme.FontTiny).Width + 16;
                DrawAdminBadge(g, titleX + tw + 16 + rw, 15);
            }

            string summary = Theme.Ellipsis(Data.Summary, Theme.FontSmall, Width - titleX - 180);
            TextRenderer.DrawText(g, summary, Theme.FontSmall,
                new Rectangle(titleX, 39, Width - titleX - 170, 20), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            // Size and count
            TextRenderer.DrawText(g, Data.SizeLabel, Theme.FontSemibold,
                new Rectangle(Width - 150, 14, 110, 20), Data.Risk == Risk.Deep ? Theme.Warn : Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Data.CountLabel, Theme.FontTiny,
                new Rectangle(Width - 150, 38, 110, 18), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);

            // Chevron
            _chevronRect = new Rectangle(Width - 32, 28, 20, 20);
            TextRenderer.DrawText(g, _expanded ? "\uE70E" : "\uE70D", Theme.FontIconSmall,
                _chevronRect, _hover ? Theme.Text : Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            if (!_expanded) return;

            using (Pen p = new Pen(Theme.BorderSoft))
                g.DrawLine(p, 100, 72, Width - 20, 72);

            // Detail
            TextRenderer.DrawText(g, Data.Detail ?? "", Theme.FontSmall,
                new Rectangle(100, 84, Width - 140, 76), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.Left);

            // Path box
            if (!string.IsNullOrEmpty(Data.Path))
            {
                Rectangle box = new Rectangle(100, 164, Width - 140, 38);
                using (SolidBrush b = new SolidBrush(Theme.Panel))
                    Theme.FillRound(g, b, box, 7);
                using (Pen p = new Pen(Theme.BorderSoft))
                    Theme.DrawRound(g, p, box, 7);
                TextRenderer.DrawText(g, "\uE8B7", Theme.FontTiny,
                    new Rectangle(box.X + 10, box.Y + 10, 16, 16), Theme.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                string path = Data.Path;
                if (path.Length > 110) path = path.Substring(0, 48) + " … " + path.Substring(path.Length - 55);
                TextRenderer.DrawText(g, path, Theme.FontMono,
                    new Rectangle(box.X + 32, box.Y + 10, box.Width - 42, 18), Theme.Sub,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            }

            // Warning
            int linkY = Height - 34;
            if (!string.IsNullOrEmpty(Data.Warning))
            {
                Rectangle wb = new Rectangle(100, 210, Width - 140, 44);
                using (SolidBrush b = new SolidBrush(Theme.WarnSoft))
                    Theme.FillRound(g, b, wb, 7);
                TextRenderer.DrawText(g, "\uE7BA", Theme.FontTiny,
                    new Rectangle(wb.X + 10, wb.Y + 4, 16, 16), Theme.Warn,
                    TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, Data.Warning, Theme.FontTiny,
                    new Rectangle(wb.X + 32, wb.Y + 5, wb.Width - 42, 34), Theme.Warn,
                    TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.Left);
            }

            _linkRect = new Rectangle(100, linkY, 150, 20);
            TextRenderer.DrawText(g, string.IsNullOrEmpty(Data.Path) ? "打开默认应用设置  ›" : "在资源管理器中打开  ›",
                Theme.FontTiny, _linkRect, _linkHover ? Theme.Accent : Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);

            string vendor = Data.Vendor;
            TextRenderer.DrawText(g, vendor, Theme.FontTiny,
                new Rectangle(Width - 200, linkY, 178, 20), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
        }

        private void DrawAdminBadge(Graphics g, int x, int y)
        {
            string text = "需管理员";
            int w = TextRenderer.MeasureText(text, Theme.FontTiny).Width + 16;
            Rectangle r = new Rectangle(x, y + 1, w, 19);
            using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Blue, 24)))
                Theme.FillRound(g, b, r, 9);
            TextRenderer.DrawText(g, text, Theme.FontTiny, r, Theme.Blue,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        private void DrawRiskBadge(Graphics g, int x, int y)
        {
            Color c;
            string text = Data.RiskLabel;
            if (Data.Risk == Risk.Recommended) c = Theme.Accent;
            else if (Data.Risk == Risk.Caution) c = Theme.Warn;
            else c = Theme.Danger;
            int w = TextRenderer.MeasureText(text, Theme.FontTiny).Width + 16;
            Rectangle r = new Rectangle(x, y + 1, w, 19);
            using (SolidBrush b = new SolidBrush(Theme.Alpha(c, 24)))
                Theme.FillRound(g, b, r, 9);
            TextRenderer.DrawText(g, text, Theme.FontTiny, r, c,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class EmptyState : Control
    {
        public string Title = "没有发现可清理的项目";
        public string Subtitle = "你的软件环境很干净，或尚未开始扫描。";

        public EmptyState()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = Width / 2;
            int cy = Math.Max(110, Height / 2 - 40);
            using (SolidBrush b = new SolidBrush(Theme.AccentSoft))
                g.FillEllipse(b, cx - 38, cy - 38, 76, 76);
            using (Pen p = new Pen(Theme.Alpha(Theme.Accent, 90), 1.5f))
                g.DrawEllipse(p, cx - 38, cy - 38, 76, 76);
            TextRenderer.DrawText(g, "\uE73E", Theme.FontIcon,
                new Rectangle(cx - 20, cy - 20, 40, 40), Theme.Accent,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Title, Theme.FontSection,
                new Rectangle(0, cy + 54, Width, 28), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, Subtitle, Theme.FontSmall,
                new Rectangle(0, cy + 84, Width, 24), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter);
        }
    }

    public class QuarantineCard : Control
    {
        public Manifest Data;
        private readonly AccentButton _restore;
        private readonly AccentButton _delete;

        public QuarantineCard()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;

            _restore = new AccentButton();
            _restore.Variant = ButtonVariant.Ghost;
            _restore.Text = "还原";
            _restore.Font = Theme.FontSmall;
            _restore.Size = new Size(74, 32);
            _restore.Click += delegate { if (RestoreRequested != null) RestoreRequested(this, EventArgs.Empty); };
            Controls.Add(_restore);

            _delete = new AccentButton();
            _delete.Variant = ButtonVariant.Subtle;
            _delete.Text = "删除";
            _delete.Font = Theme.FontSmall;
            _delete.Size = new Size(74, 32);
            _delete.Click += delegate { if (DeleteRequested != null) DeleteRequested(this, EventArgs.Empty); };
            Controls.Add(_delete);
            Height = 92;
        }

        public event EventHandler RestoreRequested;
        public event EventHandler DeleteRequested;

        public void SetManifest(Manifest m)
        {
            Data = m;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_restore == null || _delete == null) return;
            _restore.Location = new Point(Width - 176, 30);
            _delete.Location = new Point(Width - 94, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (SolidBrush b = new SolidBrush(Theme.Card))
                Theme.FillRound(g, b, r, 11);
            using (Pen p = new Pen(Theme.Border))
                Theme.DrawRound(g, p, r, 11);
            using (SolidBrush b = new SolidBrush(Theme.AccentSoft))
                Theme.FillRound(g, b, new Rectangle(18, 23, 42, 42), 11);
            TextRenderer.DrawText(g, "\uE7B8", Theme.FontIcon,
                new Rectangle(18, 23, 42, 42), Theme.Accent,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            if (Data == null) return;
            string date = Data.CreatedAt ?? "";
            TextRenderer.DrawText(g, date + " 的清理", Theme.FontSemibold,
                new Rectangle(76, 18, Width - 280, 22), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            TextRenderer.DrawText(g, Data.ItemCount + " 个项目 · " + Fmt.Bytes(Data.TotalBytes) + " · 文件已隔离",
                Theme.FontSmall, new Rectangle(76, 42, Width - 280, 20), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "可随时还原", Theme.FontTiny,
                new Rectangle(76, 63, Width - 280, 16), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
        }
    }
}
