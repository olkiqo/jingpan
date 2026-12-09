using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace JingPan
{
    public class BufferedControl : Control
    {
        public BufferedControl()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Parent paints; custom controls draw their own background.
        }
    }

    public class CardPanel : Panel
    {
        public int Radius = 12;
        public Color FillColor = Theme.Card;
        public Color BorderColor = Theme.Border;
        public bool DrawBorder = true;

        public CardPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Card;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (SolidBrush b = new SolidBrush(FillColor))
                Theme.FillRound(g, b, r, Radius);
            if (DrawBorder)
            {
                using (Pen p = new Pen(BorderColor))
                    Theme.DrawRound(g, p, r, Radius);
            }
            base.OnPaint(e);
        }
    }

    public enum ButtonVariant
    {
        Primary,
        Ghost,
        Danger,
        Subtle
    }

    public class AccentButton : Control
    {
        public ButtonVariant Variant = ButtonVariant.Primary;
        public string IconGlyph;
        private bool _hover;
        private bool _down;

        public AccentButton()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Font = Theme.FontSemibold;
            Height = 42;
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            _down = false;
            Invalidate();
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) && Enabled)
                OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);

            Color fill;
            Color border = Color.Transparent;
            Color text;
            if (!Enabled)
            {
                fill = Theme.CardRaised;
                text = Theme.Muted;
            }
            else if (Variant == ButtonVariant.Primary)
            {
                fill = _down ? Theme.AccentDark : (_hover ? Theme.Blend(Theme.Accent, Color.White, 0.12f) : Theme.Accent);
                text = Color.FromArgb(255, 7, 20, 16);
            }
            else if (Variant == ButtonVariant.Danger)
            {
                fill = _down ? Color.FromArgb(255, 190, 60, 60) : (_hover ? Color.FromArgb(255, 220, 80, 80) : Color.FromArgb(255, 200, 66, 66));
                text = Color.White;
            }
            else if (Variant == ButtonVariant.Ghost)
            {
                fill = _hover ? Theme.CardHover : Color.Transparent;
                border = _hover ? Theme.Border : Theme.Border;
                text = Theme.Text;
            }
            else
            {
                fill = _hover ? Theme.CardHover : Theme.CardRaised;
                text = Theme.Text;
            }

            if (fill.A > 0)
            {
                using (SolidBrush b = new SolidBrush(fill))
                    Theme.FillRound(g, b, r, 9);
            }
            if (border.A > 0)
            {
                using (Pen p = new Pen(border))
                    Theme.DrawRound(g, p, r, 9);
            }

            int textW = TextRenderer.MeasureText(Text, Font).Width;
            int iconW = string.IsNullOrEmpty(IconGlyph) ? 0 : 18;
            int total = textW + iconW + (iconW > 0 ? 6 : 0);
            int x = (Width - total) / 2;
            if (!string.IsNullOrEmpty(IconGlyph))
            {
                TextRenderer.DrawText(g, IconGlyph, Theme.FontIcon,
                    new Rectangle(x, (Height - 18) / 2, 18, 18), text,
                    TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter);
                x += 24;
            }
            TextRenderer.DrawText(g, Text, Font,
                new Rectangle(x, 0, textW + 4, Height), text,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    public class IconButton : Control
    {
        public string Glyph;
        private bool _hover;

        public IconButton()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Size = new Size(34, 34);
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (_hover)
            {
                using (SolidBrush b = new SolidBrush(Theme.CardHover))
                    Theme.FillRound(g, b, new Rectangle(0, 0, Width - 1, Height - 1), 8);
            }
            TextRenderer.DrawText(g, Glyph, Theme.FontIcon, new Rectangle(0, 0, Width, Height),
                _hover ? Theme.Text : Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class Pill : Control
    {
        public Color PillBack = Theme.AccentSoft;
        public Color PillFore = Theme.Accent;
        public int Radius = 9;
        private string _text;

        public Pill()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = Theme.FontTiny;
            Height = 20;
        }

        public override string Text
        {
            get { return _text; }
            set
            {
                _text = value;
                AutoSizeNow();
                Invalidate();
            }
        }

        private void AutoSizeNow()
        {
            Width = TextRenderer.MeasureText(_text == null ? "" : _text, Font).Width + 16;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (SolidBrush b = new SolidBrush(PillBack))
                Theme.FillRound(g, b, r, Radius);
            TextRenderer.DrawText(g, _text, Font, r, PillFore,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class FilterChip : Control
    {
        public bool Selected;
        public int Count;
        private bool _hover;
        private string _label;

        public FilterChip()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Font = Theme.FontSmall;
            Height = 32;
            BackColor = Color.Transparent;
        }

        public string Label
        {
            get { return _label; }
            set
            {
                _label = value;
                Width = TextRenderer.MeasureText(_label, Font).Width + 48;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color fill = Selected ? Theme.AccentSoft : (_hover ? Theme.CardHover : Color.Transparent);
            Color border = Selected ? Theme.Alpha(Theme.Accent, 110) : Theme.Border;
            Color text = Selected ? Theme.Accent : Theme.Sub;
            using (SolidBrush b = new SolidBrush(fill))
                Theme.FillRound(g, b, r, 16);
            using (Pen p = new Pen(border))
                Theme.DrawRound(g, p, r, 16);
            TextRenderer.DrawText(g, _label, Font, new Rectangle(12, 0, Width - 42, Height), text,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            string c = Count.ToString();
            int cw = TextRenderer.MeasureText(c, Theme.FontTiny).Width;
            Rectangle cr = new Rectangle(Width - cw - 14, (Height - 18) / 2, cw + 8, 18);
            using (SolidBrush b = new SolidBrush(Selected ? Theme.Alpha(Theme.Accent, 30) : Theme.CardRaised))
                Theme.FillRound(g, b, cr, 8);
            TextRenderer.DrawText(g, c, Theme.FontTiny, cr, text,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    public class RoundCheck : Control
    {
        private bool _hover;
        private bool _checked;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public RoundCheck()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            AutoSize = false;
            Size = new Size(20, 20);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Checked = !Checked;
            }
            base.OnMouseDown(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space) Checked = !Checked;
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(1, 1, 18, 18);
            if (Checked)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    Theme.FillRound(g, b, r, 5);
                using (Pen p = new Pen(Color.FromArgb(255, 6, 22, 17), 2f))
                {
                    p.StartCap = LineCap.Round;
                    p.EndCap = LineCap.Round;
                    g.DrawLines(p, new Point[]
                    {
                        new Point(5, 10), new Point(9, 14), new Point(16, 6)
                    });
                }
            }
            else
            {
                using (SolidBrush b = new SolidBrush(_hover ? Theme.CardHover : Color.Transparent))
                    Theme.FillRound(g, b, r, 5);
                using (Pen p = new Pen(_hover ? Theme.Muted : Theme.Border, 1.4f))
                    Theme.DrawRound(g, p, r, 5);
            }
        }
    }

    public class ToggleSwitch : Control
    {
        public bool Checked;
        private bool _hover;

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(42, 24);
            Cursor = Cursors.Hand;
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { Checked = !Checked; Invalidate(); }
            base.OnMouseDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle track = new Rectangle(0, 2, Width - 1, Height - 5);
            Color fill = Checked ? Theme.Accent : (_hover ? Theme.Border : Theme.CardRaised);
            using (SolidBrush b = new SolidBrush(fill))
                Theme.FillRound(g, b, track, track.Height / 2);
            if (!Checked)
            {
                using (Pen p = new Pen(Theme.Border))
                    Theme.DrawRound(g, p, track, track.Height / 2);
            }
            int knob = Height - 8;
            int kx = Checked ? Width - knob - 4 : 4;
            using (SolidBrush b = new SolidBrush(Checked ? Color.FromArgb(255, 7, 20, 16) : Theme.Sub))
                g.FillEllipse(b, kx, 4, knob, knob);
        }
    }

    public class NavButton : Control
    {
        private bool _selected;
        public string IconGlyph;
        private bool _hover;

        public bool Selected
        {
            get { return _selected; }
            set { if (_selected != value) { _selected = value; Invalidate(); } }
        }

        public NavButton()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand;
            Font = Theme.FontMedium;
            Height = 46;
            BackColor = Color.Transparent;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
                OnClick(EventArgs.Empty);
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(12, 2, Width - 24, Height - 4);
            if (Selected || _hover)
            {
                using (SolidBrush b = new SolidBrush(Selected ? Theme.AccentSoft : Theme.CardHover))
                    Theme.FillRound(g, b, r, 9);
            }
            if (Selected)
            {
                using (SolidBrush b = new SolidBrush(Theme.Accent))
                    Theme.FillRound(g, b, new Rectangle(0, 14, 3, Height - 28), 2);
            }
            Color c = Selected ? Theme.Accent : (_hover ? Theme.Text : Theme.Sub);
            TextRenderer.DrawText(g, IconGlyph, Theme.FontIcon,
                new Rectangle(26, 0, 22, Height), c,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(g, Text, Font,
                new Rectangle(58, 0, Width - 66, Height), c,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    public class ScrollPanel : Panel
    {
        public ScrollPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            AutoScroll = true;
            BackColor = Theme.Bg;
            HorizontalScroll.Visible = false;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { Native.SetWindowTheme(Handle, "DarkMode_Explorer", null); } catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Bg)) e.Graphics.FillRectangle(b, ClientRectangle);
            if (VerticalScroll.Visible && ClientSize.Height > 20)
            {
                Graphics g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int trackX = Width - 8;
                int trackTop = 3;
                int trackH = ClientSize.Height - 6;
                using (SolidBrush b = new SolidBrush(Theme.CardRaised))
                    Theme.FillRound(g, b, new Rectangle(trackX, trackTop, 4, trackH), 2);
                int min = VerticalScroll.Minimum;
                int max = VerticalScroll.Maximum;
                int large = Math.Max(1, VerticalScroll.LargeChange);
                int range = max - min + large;
                if (range > 0)
                {
                    int thumbH = Math.Max(28, trackH * large / range);
                    int denom = Math.Max(1, max - min);
                    int thumbY = trackTop + (trackH - thumbH) * (VerticalScroll.Value - min) / denom;
                    using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Accent, 170)))
                        Theme.FillRound(g, b, new Rectangle(trackX, thumbY, 4, thumbH), 2);
                }
            }
        }
    }

    public class SectionLabel : Control
    {
        public SectionLabel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Font = Theme.FontSection;
            ForeColor = Theme.Text;
            Height = 28;
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(0, 0, Width, Height), ForeColor,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        }
    }

    public class TitleBar : Control
    {
        private readonly Form _form;
        private int _hover = -1;
        private Rectangle _min, _max, _close;

        public TitleBar(Form form)
        {
            _form = form;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            Height = 46;
            BackColor = Theme.Bg;
        }

        private void LayoutButtons()
        {
            int w = 44;
            _close = new Rectangle(Width - w, 0, w, Height);
            _max = new Rectangle(Width - w * 2, 0, w, Height);
            _min = new Rectangle(Width - w * 3, 0, w, Height);
        }

        protected override void OnResize(EventArgs e) { LayoutButtons(); base.OnResize(e); }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1;
            if (_close.Contains(e.Location)) h = 2;
            else if (_max.Contains(e.Location)) h = 1;
            else if (_min.Contains(e.Location)) h = 0;
            if (h != _hover) { _hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (_close.Contains(e.Location)) { _form.Close(); return; }
            if (_max.Contains(e.Location))
            {
                _form.WindowState = _form.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal : FormWindowState.Maximized;
                Invalidate();
                return;
            }
            if (_min.Contains(e.Location)) { _form.WindowState = FormWindowState.Minimized; return; }
            Native.DragWindow(_form.Handle);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.X < Width - 132)
            {
                _form.WindowState = _form.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal : FormWindowState.Maximized;
            }
            base.OnMouseDoubleClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);

            DrawLogo(g, new Rectangle(20, 9, 28, 28));
            TextRenderer.DrawText(g, AppInfo.ShortName, Theme.FontSemibold, new Rectangle(58, 5, 120, 22), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "CLEANSWEEP · BY PES", Theme.FontTiny, new Rectangle(59, 25, 160, 16), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "v" + AppInfo.Version, Theme.FontTiny,
                new Rectangle(Width - 210, 5, 70, 22), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.VerticalCenter | TextFormatFlags.Right);

            using (Pen p = new Pen(Theme.BorderSoft))
                g.DrawLine(p, 0, Height - 1, Width, Height - 1);

            DrawButton(g, _min, 0);
            DrawButton(g, _max, 1);
            DrawButton(g, _close, 2);
        }

        private void DrawButton(Graphics g, Rectangle r, int idx)
        {
            if (_hover == idx)
            {
                Color c = idx == 2 ? Color.FromArgb(255, 196, 52, 58) : Theme.CardHover;
                using (SolidBrush b = new SolidBrush(c))
                    Theme.FillRound(g, b, new Rectangle(r.X + 4, 6, r.Width - 8, r.Height - 12), 7);
            }
            Color fg = _hover == idx ? (idx == 2 ? Color.White : Theme.Text) : Theme.Sub;
            int cx = r.X + r.Width / 2;
            int cy = r.Y + r.Height / 2;
            using (Pen p = new Pen(fg, 1.2f))
            {
                if (idx == 0) g.DrawLine(p, cx - 5, cy, cx + 5, cy);
                else if (idx == 1)
                {
                    if (_form.WindowState == FormWindowState.Maximized)
                    {
                        g.DrawRectangle(p, cx - 5, cy - 5, 7, 7);
                        g.DrawRectangle(p, cx - 1, cy - 1, 7, 7);
                    }
                    else g.DrawRectangle(p, cx - 5, cy - 5, 10, 10);
                }
                else
                {
                    g.DrawLine(p, cx - 5, cy - 5, cx + 5, cy + 5);
                    g.DrawLine(p, cx + 5, cy - 5, cx - 5, cy + 5);
                }
            }
        }

        public static void DrawLogo(Graphics g, Rectangle r)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath bg = Theme.RoundRect(r, 8))
            using (LinearGradientBrush lb = new LinearGradientBrush(r,
                Color.FromArgb(255, 20, 64, 51), Color.FromArgb(255, 9, 20, 18), 55f))
                g.FillPath(lb, bg);

            Rectangle s = new Rectangle(r.X + r.Width / 4, r.Y + r.Height / 5,
                r.Width / 2, r.Height * 3 / 5);
            using (GraphicsPath shield = new GraphicsPath())
            {
                shield.AddPolygon(new Point[]
                {
                    new Point(s.X + s.Width / 2, s.Y),
                    new Point(s.Right, s.Y + s.Height / 4),
                    new Point(s.Right - s.Width / 12, s.Y + s.Height * 3 / 4),
                    new Point(s.X + s.Width / 2, s.Bottom),
                    new Point(s.X + s.Width / 12, s.Y + s.Height * 3 / 4),
                    new Point(s.X, s.Y + s.Height / 4)
                });
                using (SolidBrush b = new SolidBrush(Theme.Accent)) g.FillPath(b, shield);
            }
            using (SolidBrush b = new SolidBrush(Color.FromArgb(255, 8, 24, 20)))
            {
                int cx = r.X + r.Width / 2;
                int cy = r.Y + r.Height / 2 + 1;
                Point[] star = new Point[]
                {
                    new Point(cx, cy - 8), new Point(cx + 3, cy - 2), new Point(cx + 8, cy),
                    new Point(cx + 3, cy + 2), new Point(cx, cy + 8), new Point(cx - 3, cy + 2),
                    new Point(cx - 8, cy), new Point(cx - 3, cy - 2)
                };
                g.FillPolygon(b, star);
            }
        }
    }

    public class HeroPanel : CardPanel
    {
        public AccentButton Primary;
        public AccentButton Secondary;
        private long _size;
        private int _selected, _total, _rec, _cau, _deep;

        public HeroPanel()
        {
            FillColor = Theme.Card;
            Radius = 14;
            Primary = new AccentButton();
            Primary.Text = "立即扫描";
            Primary.IconGlyph = "\uE721";
            Primary.Size = new Size(172, 44);
            Primary.Click += delegate { if (PrimaryClick != null) PrimaryClick(this, EventArgs.Empty); };
            Controls.Add(Primary);

            Secondary = new AccentButton();
            Secondary.Variant = ButtonVariant.Ghost;
            Secondary.Text = "重新扫描";
            Secondary.IconGlyph = "\uE72C";
            Secondary.Size = new Size(172, 38);
            Secondary.Visible = false;
            Secondary.Click += delegate { if (SecondaryClick != null) SecondaryClick(this, EventArgs.Empty); };
            Controls.Add(Secondary);
        }

        public event EventHandler PrimaryClick;
        public event EventHandler SecondaryClick;

        public void SetData(long size, int selected, int total, int rec, int cau, int deep, bool scanned)
        {
            _size = size;
            _selected = selected;
            _total = total;
            _rec = rec;
            _cau = cau;
            _deep = deep;
            Primary.Text = scanned ? "一键清理" : "立即扫描";
            Primary.IconGlyph = scanned ? "\uE74D" : "\uE721";
            Primary.Enabled = scanned ? selected > 0 : true;
            Secondary.Visible = scanned;
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Primary != null) Primary.Location = new Point(Width - 196, 28);
            if (Secondary != null) Secondary.Location = new Point(Width - 196, 82);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath p = Theme.RoundRect(r, Radius))
            using (LinearGradientBrush b = new LinearGradientBrush(r,
                Color.FromArgb(255, 18, 35, 31), Color.FromArgb(255, 17, 24, 32), 35f))
                g.FillPath(b, p);
            using (Pen pen = new Pen(Color.FromArgb(60, 53, 224, 161)))
                Theme.DrawRound(g, pen, r, Radius);
            using (SolidBrush b = new SolidBrush(Theme.Alpha(Theme.Accent, 8)))
                g.FillEllipse(b, Width - 210, -110, 300, 300);

            TextRenderer.DrawText(g, "本次可清理", Theme.FontSmall,
                new Rectangle(26, 20, 240, 20), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            string sizeText = Fmt.Bytes(_size);
            TextRenderer.DrawText(g, sizeText, Theme.FontHero,
                new Rectangle(24, 38, Width - 250, 58), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            TextRenderer.DrawText(g, "已选 " + _selected + " 项 · 扫描到 " + _total + " 项",
                Theme.FontSmall, new Rectangle(26, 100, Width - 250, 20), Theme.Sub,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);

            // segmented bar
            Rectangle bar = new Rectangle(26, Height - 34, Math.Max(10, Width - 52), 7);
            using (SolidBrush b = new SolidBrush(Theme.CardRaised))
                Theme.FillRound(g, b, bar, 3);
            int count = _rec + _cau + _deep;
            if (count > 0)
            {
                float x = bar.X;
                float total = count;
                DrawSegment(g, ref x, bar, _rec / total, Theme.Accent);
                DrawSegment(g, ref x, bar, _cau / total, Theme.Warn);
                DrawSegment(g, ref x, bar, _deep / total, Theme.Danger);
            }
            TextRenderer.DrawText(g, "推荐 " + _rec, Theme.FontTiny,
                new Rectangle(26, Height - 23, 90, 16), Theme.Accent,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "谨慎 " + _cau, Theme.FontTiny,
                new Rectangle(100, Height - 23, 90, 16), Theme.Warn,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
            TextRenderer.DrawText(g, "深度 " + _deep, Theme.FontTiny,
                new Rectangle(174, Height - 23, 90, 16), Theme.Danger,
                TextFormatFlags.NoPadding | TextFormatFlags.Left);
        }

        private void DrawSegment(Graphics g, ref float x, Rectangle bar, float ratio, Color color)
        {
            if (ratio <= 0) return;
            float w = bar.Width * ratio;
            Rectangle seg = new Rectangle((int)x, bar.Y, (int)Math.Ceiling(w), bar.Height);
            using (GraphicsPath clip = Theme.RoundRect(bar, 3))
            {
                Region old = g.Clip;
                g.SetClip(clip);
                using (SolidBrush b = new SolidBrush(color))
                    g.FillRectangle(b, seg);
                g.Clip = old;
            }
            x += w;
        }
    }

    public class LoadingOverlay : Control
    {
        private readonly Timer _timer;
        private int _phase;
        private string _status = "正在扫描…";
        private int _percent;
        private bool _active;

        public LoadingOverlay()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw |
                     ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Bg;
            _timer = new Timer();
            _timer.Interval = 50;
            _timer.Tick += delegate
            {
                _phase = (_phase + 1) % 60;
                if (_active) Invalidate();
            };
        }

        public void Start(string status)
        {
            _status = status;
            _percent = 0;
            _active = true;
            Visible = true;
            BringToFront();
            _timer.Start();
            Invalidate();
        }

        public void SetStatus(string status, int percent)
        {
            _status = status;
            _percent = percent;
            Invalidate();
        }

        public void Stop()
        {
            _active = false;
            _timer.Stop();
            Visible = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);

            int cx = Width / 2;
            int cy = Height / 2 - 36;
            for (int i = 0; i < 3; i++)
            {
                int d = 10 + (int)(8 * Math.Abs(Math.Sin((_phase + i * 12) * Math.PI / 45.0)));
                int a = 80 + (int)(120 * Math.Abs(Math.Sin((_phase + i * 12) * Math.PI / 45.0)));
                using (SolidBrush b = new SolidBrush(Color.FromArgb(a, Theme.Accent)))
                    g.FillEllipse(b, cx - 34 + i * 24 - d / 2, cy - d / 2, d, d);
            }
            TextRenderer.DrawText(g, _status, Theme.FontMedium,
                new Rectangle(0, cy + 24, Width, 24), Theme.Text,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter);
            Rectangle bar = new Rectangle(cx - 130, cy + 56, 260, 4);
            using (SolidBrush b = new SolidBrush(Theme.CardRaised))
                Theme.FillRound(g, b, bar, 2);
            int w = Math.Max(8, bar.Width * Math.Max(0, Math.Min(100, _percent)) / 100);
            using (SolidBrush b = new SolidBrush(Theme.Accent))
                Theme.FillRound(g, b, new Rectangle(bar.X, bar.Y, w, bar.Height), 2);
            TextRenderer.DrawText(g, "文件不会直接删除，会先移入隔离区", Theme.FontTiny,
                new Rectangle(0, cy + 72, Width, 18), Theme.Muted,
                TextFormatFlags.NoPadding | TextFormatFlags.HorizontalCenter);
        }
    }
}
