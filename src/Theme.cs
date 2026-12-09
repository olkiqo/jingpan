using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace JingPan
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(255, 10, 14, 18);
        public static readonly Color Sidebar = Color.FromArgb(255, 13, 18, 24);
        public static readonly Color Card = Color.FromArgb(255, 17, 24, 32);
        public static readonly Color CardHover = Color.FromArgb(255, 22, 31, 41);
        public static readonly Color CardRaised = Color.FromArgb(255, 21, 30, 39);
        public static readonly Color Border = Color.FromArgb(255, 30, 42, 54);
        public static readonly Color BorderSoft = Color.FromArgb(255, 24, 34, 44);
        public static readonly Color Text = Color.FromArgb(255, 232, 240, 247);
        public static readonly Color Sub = Color.FromArgb(255, 143, 163, 181);
        public static readonly Color Muted = Color.FromArgb(255, 95, 114, 133);
        public static readonly Color Accent = Color.FromArgb(255, 53, 224, 161);
        public static readonly Color AccentDark = Color.FromArgb(255, 24, 170, 126);
        public static readonly Color AccentSoft = Color.FromArgb(255, 20, 56, 46);
        public static readonly Color Warn = Color.FromArgb(255, 255, 176, 32);
        public static readonly Color WarnSoft = Color.FromArgb(255, 55, 42, 18);
        public static readonly Color Danger = Color.FromArgb(255, 255, 107, 107);
        public static readonly Color DangerSoft = Color.FromArgb(255, 58, 28, 30);
        public static readonly Color Blue = Color.FromArgb(255, 90, 169, 255);
        public static readonly Color Purple = Color.FromArgb(255, 167, 139, 250);
        public static readonly Color Panel = Color.FromArgb(255, 14, 20, 26);

        public static readonly Font FontBody;
        public static readonly Font FontSmall;
        public static readonly Font FontTiny;
        public static readonly Font FontMedium;
        public static readonly Font FontSemibold;
        public static readonly Font FontSection;
        public static readonly Font FontPageTitle;
        public static readonly Font FontHero;
        public static readonly Font FontIcon;
        public static readonly Font FontIconSmall;
        public static readonly Font FontMono;

        static Theme()
        {
            FontBody = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            FontSmall = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            FontTiny = new Font("Microsoft YaHei UI", 8f, FontStyle.Regular, GraphicsUnit.Point);
            FontMedium = new Font("Microsoft YaHei UI", 10f, FontStyle.Regular, GraphicsUnit.Point);
            FontSemibold = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
            FontSection = new Font("Microsoft YaHei UI", 12f, FontStyle.Bold, GraphicsUnit.Point);
            FontPageTitle = new Font("Microsoft YaHei UI", 21f, FontStyle.Bold, GraphicsUnit.Point);
            FontHero = new Font("Segoe UI Light", 34f, FontStyle.Regular, GraphicsUnit.Point);
            FontIcon = new Font("Segoe MDL2 Assets", 12f, FontStyle.Regular, GraphicsUnit.Point);
            FontIconSmall = new Font("Segoe MDL2 Assets", 10f, FontStyle.Regular, GraphicsUnit.Point);
            FontMono = new Font("Consolas", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Color VendorColor(string key)
        {
            if (key == "baidu") return Blue;
            if (key == "quark") return Purple;
            if (key == "thunder") return Color.FromArgb(255, 79, 195, 247);
            return Warn;
        }

        public static string VendorShort(string vendor)
        {
            if (vendor == Rules.Vendor.Baidu) return "百";
            if (vendor == Rules.Vendor.Quark) return "夸";
            if (vendor == Rules.Vendor.Thunder) return "迅";
            return "他";
        }

        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            GraphicsPath p = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Brush b, Rectangle r, int radius)
        {
            using (GraphicsPath p = RoundRect(r, radius)) g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, Pen pen, Rectangle r, int radius)
        {
            using (GraphicsPath p = RoundRect(r, radius)) g.DrawPath(pen, p);
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, Rectangle rect,
            TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, font, rect, color, flags | TextFormatFlags.NoPadding);
        }

        public static void DrawText(Graphics g, string text, Font font, Color color, int x, int y)
        {
            TextRenderer.DrawText(g, text, font, new Point(x, y), color, TextFormatFlags.NoPadding);
        }

        public static string Ellipsis(string text, Font font, int width)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (TextRenderer.MeasureText(text, font).Width <= width) return text;
            string s = text;
            while (s.Length > 2 && TextRenderer.MeasureText(s + "…", font).Width > width)
                s = s.Substring(0, s.Length - 1);
            return s + "…";
        }

        public static Color Alpha(Color c, int a)
        {
            return Color.FromArgb(a, c.R, c.G, c.B);
        }

        public static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static void DrawGlowDot(Graphics g, int cx, int cy, int r, Color c)
        {
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddEllipse(cx - r, cy - r, r * 2, r * 2);
                using (PathGradientBrush b = new PathGradientBrush(p))
                {
                    b.CenterColor = Alpha(c, 90);
                    b.SurroundColors = new Color[] { Alpha(c, 0) };
                    g.FillPath(b, p);
                }
            }
        }
    }
}
