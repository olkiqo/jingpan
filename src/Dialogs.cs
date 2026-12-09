using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JingPan
{
    public class DarkDialog : Form
    {
        private bool _dragging;
        private Point _start;
        protected string Headline = "";
        protected string Subline = "";

        public DarkDialog()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkWindow(Handle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Theme.Bg))
                g.FillRectangle(b, ClientRectangle);
            using (Pen p = new Pen(Theme.Border))
            {
                Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
                Theme.DrawRound(g, p, r, 14);
            }
            TextRenderer.DrawText(g, Headline, Theme.FontSection,
                new Rectangle(30, 24, Width - 90, 30), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            if (!string.IsNullOrEmpty(Subline))
            {
                TextRenderer.DrawText(g, Subline, Theme.FontSmall,
                    new Rectangle(30, 55, Width - 60, 22), Theme.Sub,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left);
            }
            // close button
            TextRenderer.DrawText(g, "\uE8BB", Theme.FontIconSmall,
                new Rectangle(Width - 48, 22, 24, 24), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (new Rectangle(Width - 52, 14, 38, 38).Contains(e.Location))
                {
                    DialogResult = DialogResult.Cancel;
                    Close();
                    return;
                }
                _dragging = true;
                _start = e.Location;
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (_dragging)
            {
                Point p = PointToScreen(e.Location);
                Location = new Point(p.X - _start.X, p.Y - _start.Y);
            }
            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            _dragging = false;
            base.OnMouseUp(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); }
            base.OnKeyDown(e);
        }
    }

    public class ConfirmDialog : DarkDialog
    {
        private readonly List<Finding> _items;
        private readonly ToggleSwitch _lock;
        private readonly ToggleSwitch _assoc;
        private readonly AccentButton _ok;
        private readonly AccentButton _cancel;
        private readonly bool _hasDeep;
        private readonly bool _hasAssoc;

        public CleanOptions Options = new CleanOptions();

        public ConfirmDialog(List<Finding> items, bool isAdmin)
        {
            _items = items;
            Headline = "确认清理";
            Subline = "文件不会直接删除，会先移入隔离区，可随时还原。";
            Width = 580;
            Height = 510;

            long size = 0;
            int rec = 0, cau = 0, deep = 0;
            foreach (Finding f in items)
            {
                size += f.Size;
                if (f.Risk == Risk.Recommended) rec++;
                else if (f.Risk == Risk.Caution) cau++;
                else deep++;
            }
            _hasDeep = deep > 0;
            _hasAssoc = false;
            int admin = 0;
            foreach (Finding f in items)
            {
                if (f.IsAssociation) _hasAssoc = true;
                if (f.RequiresAdmin) admin++;
            }
            if (admin > 0 && !isAdmin)
                Subline = "文件先移入隔离区，可随时还原；其中 " + admin + " 项需要管理员权限，确认后会弹出 UAC 提示。";

            _lock = new ToggleSwitch();
            _lock.Checked = true;
            _lock.Location = new Point(Width - 74, 330);
            Controls.Add(_lock);

            _assoc = new ToggleSwitch();
            _assoc.Checked = true;
            _assoc.Location = new Point(Width - 74, 388);
            _assoc.Visible = _hasAssoc;
            Controls.Add(_assoc);

            _cancel = new AccentButton();
            _cancel.Variant = ButtonVariant.Ghost;
            _cancel.Text = "取消";
            _cancel.Size = new Size(104, 40);
            _cancel.Location = new Point(Width - 264, Height - 62);
            _cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_cancel);

            _ok = new AccentButton();
            _ok.Text = "确认清理";
            _ok.IconGlyph = "\uE74D";
            _ok.Size = new Size(142, 40);
            _ok.Location = new Point(Width - 146, Height - 62);
            _ok.Click += delegate
            {
                Options.LockComponents = _lock.Checked;
                Options.RestoreAssociations = _assoc.Checked;
                DialogResult = DialogResult.OK;
                Close();
            };
            Controls.Add(_ok);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            long size = 0;
            int rec = 0, cau = 0, deep = 0;
            foreach (Finding f in _items)
            {
                size += f.Size;
                if (f.Risk == Risk.Recommended) rec++;
                else if (f.Risk == Risk.Caution) cau++;
                else deep++;
            }

            TextRenderer.DrawText(g, "预计释放", Theme.FontSmall,
                new Rectangle(30, 88, 120, 20), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            TextRenderer.DrawText(g, Fmt.Bytes(size), Theme.FontHero,
                new Rectangle(28, 104, Width - 60, 56), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "共 " + _items.Count + " 项 · 推荐 " + rec + " · 谨慎 " + cau + " · 深度 " + deep,
                Theme.FontSmall, new Rectangle(30, 162, Width - 60, 20), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);

            using (Pen p = new Pen(Theme.BorderSoft))
                g.DrawLine(p, 30, 190, Width - 30, 190);

            int y = 200;
            int shown = 0;
            foreach (Finding f in _items)
            {
                if (shown >= 4) break;
                Color c = f.Risk == Risk.Recommended ? Theme.Accent :
                          (f.Risk == Risk.Caution ? Theme.Warn : Theme.Danger);
                using (SolidBrush b = new SolidBrush(c))
                    g.FillEllipse(b, 32, y + 7, 6, 6);
                TextRenderer.DrawText(g, Theme.Ellipsis(f.Title, Theme.FontSmall, Width - 210),
                    Theme.FontSmall, new Rectangle(46, y, Width - 210, 20), Theme.Text,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, f.SizeLabel, Theme.FontTiny,
                    new Rectangle(Width - 160, y, 118, 20), Theme.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.Right | TextFormatFlags.VerticalCenter);
                y += 24;
                shown++;
            }
            if (_items.Count > shown)
            {
                TextRenderer.DrawText(g, "还有 " + (_items.Count - shown) + " 项…", Theme.FontTiny,
                    new Rectangle(32, y, Width - 64, 18), Theme.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left);
            }

            int optY = 316;
            TextRenderer.DrawText(g, "锁定组件目录，防止软件更新时自动重装", Theme.FontBody,
                new Rectangle(30, optY, Width - 110, 22), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "删除后创建一个受保护的占位目录，更新程序无法覆盖。", Theme.FontTiny,
                new Rectangle(30, optY + 21, Width - 110, 18), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);

            if (_hasAssoc)
            {
                int aY = 374;
                TextRenderer.DrawText(g, "修复被接管的默认打开方式", Theme.FontBody,
                    new Rectangle(30, aY, Width - 110, 22), Theme.Text,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left);
                TextRenderer.DrawText(g, "恢复图片、视频等格式为系统默认或你已安装的看图/播放器。", Theme.FontTiny,
                    new Rectangle(30, aY + 21, Width - 110, 18), Theme.Muted,
                    TextFormatFlags.NoPadding | TextFormatFlags.Left);
            }

            if (_hasDeep)
            {
                int wy = Height - 122;
                Rectangle wb = new Rectangle(30, wy, Width - 60, 44);
                using (SolidBrush b = new SolidBrush(Theme.DangerSoft))
                    Theme.FillRound(g, b, wb, 8);
                TextRenderer.DrawText(g, "\uE7BA", Theme.FontTiny,
                    new Rectangle(wb.X + 12, wb.Y + 5, 16, 16), Theme.Danger,
                    TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                TextRenderer.DrawText(g, "选择中包含深度清理项目，可能影响软件的内嵌网页、AI 或播放功能。",
                    Theme.FontTiny, new Rectangle(wb.X + 34, wb.Y + 6, wb.Width - 44, 32), Theme.Danger,
                    TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
            }
        }
    }

    public class ResultDialog : DarkDialog
    {
        private readonly long _freed;
        private readonly int _items;
        private readonly int _errors;
        public bool OpenQuarantine;

        public ResultDialog(long freed, int items, int errors, string detail)
        {
            _freed = freed;
            _items = items;
            _errors = errors;
            Headline = errors > 0 ? "清理完成，部分项目未处理" : "清理完成";
            Subline = errors > 0 ? "未完成的项目已保留。若被安全软件拦截，请把净界加入信任后重试。" : "捆绑组件已移入隔离区，可随时还原。";
            Width = 520;
            Height = 390;

            AccentButton done = new AccentButton();
            done.Text = "完成";
            done.Size = new Size(120, 40);
            done.Location = new Point(Width - 150, Height - 62);
            done.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(done);

            AccentButton q = new AccentButton();
            q.Variant = ButtonVariant.Ghost;
            q.Text = "查看隔离区";
            q.Size = new Size(120, 40);
            q.Location = new Point(Width - 282, Height - 62);
            q.Click += delegate { OpenQuarantine = true; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(q);

            if (errors > 0)
            {
                AccentButton log = new AccentButton();
                log.Variant = ButtonVariant.Subtle;
                log.Text = "打开日志";
                log.Size = new Size(96, 40);
                log.Location = new Point(30, Height - 62);
                log.Click += delegate { try { System.Diagnostics.Process.Start("explorer.exe", "\"" + Paths.LogRoot + "\""); } catch { } };
                Controls.Add(log);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = Width / 2;
            using (SolidBrush b = new SolidBrush(_errors > 0 ? Theme.WarnSoft : Theme.AccentSoft))
                g.FillEllipse(b, cx - 38, 84, 76, 76);
            TextRenderer.DrawText(g, _errors > 0 ? "\uE7BA" : "\uE73E", Theme.FontIcon,
                new Rectangle(cx - 20, 102, 40, 40), _errors > 0 ? Theme.Warn : Theme.Accent,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, Fmt.Bytes(_freed), Theme.FontHero,
                new Rectangle(0, 172, Width, 54), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "已清理 " + _items + " 个项目" + (_errors > 0 ? " · " + _errors + " 项失败" : ""),
                Theme.FontSmall, new Rectangle(0, 230, Width, 22), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, _errors > 0 ? "文件未删除，可重新扫描后重试。" : "文件保存在隔离区，确认无误后可彻底删除。",
                Theme.FontTiny, new Rectangle(0, 254, Width, 20), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter);
        }
    }

    public class InfoDialog : DarkDialog
    {
        private readonly string _message;

        public InfoDialog(string title, string subtitle, string message)
        {
            Headline = title;
            Subline = subtitle;
            _message = message;
            Width = 480;
            Height = 260;

            AccentButton ok = new AccentButton();
            ok.Text = "完成";
            ok.Size = new Size(120, 40);
            ok.Location = new Point(Width - 150, Height - 62);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextRenderer.DrawText(e.Graphics, _message, Theme.FontBody,
                new Rectangle(30, 94, Width - 60, 90), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.Left);
        }
    }

    public class MessageDialog : DarkDialog
    {
        private readonly string _message;
        private readonly string _okText;
        private readonly bool _danger;

        public MessageDialog(string title, string subtitle, string message, string okText, bool danger)
        {
            Headline = title;
            Subline = subtitle;
            _message = message;
            _okText = okText;
            _danger = danger;
            Width = 480;
            Height = 280;

            AccentButton cancel = new AccentButton();
            cancel.Variant = ButtonVariant.Ghost;
            cancel.Text = "取消";
            cancel.Size = new Size(100, 40);
            cancel.Location = new Point(Width - 250, Height - 62);
            cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(cancel);

            AccentButton ok = new AccentButton();
            ok.Variant = danger ? ButtonVariant.Danger : ButtonVariant.Primary;
            ok.Text = okText;
            ok.Size = new Size(126, 40);
            ok.Location = new Point(Width - 138, Height - 62);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); };
            Controls.Add(ok);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            TextRenderer.DrawText(e.Graphics, _message, Theme.FontBody,
                new Rectangle(30, 94, Width - 60, 110), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.WordBreak | TextFormatFlags.Left);
        }
    }
}
