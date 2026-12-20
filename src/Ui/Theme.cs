using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace EclipseConnection
{
    internal static class Theme
    {
        public static float Scale = 1f;

        public static readonly Color Back = Color.FromArgb(13, 14, 19);
        public static readonly Color Surface = Color.FromArgb(22, 24, 31);
        public static readonly Color SurfaceHover = Color.FromArgb(29, 32, 41);
        public static readonly Color SurfaceActive = Color.FromArgb(37, 41, 52);
        public static readonly Color Border = Color.FromArgb(40, 44, 55);
        public static readonly Color Text = Color.FromArgb(234, 236, 241);
        public static readonly Color Muted = Color.FromArgb(142, 148, 161);
        public static readonly Color Faint = Color.FromArgb(92, 98, 112);
        public static readonly Color Accent = Color.FromArgb(245, 183, 64);
        public static readonly Color AccentHover = Color.FromArgb(250, 199, 96);
        public static readonly Color AccentDown = Color.FromArgb(222, 160, 46);
        public static readonly Color AccentSoft = Color.FromArgb(58, 46, 22);
        public static readonly Color Good = Color.FromArgb(70, 212, 143);
        public static readonly Color GoodSoft = Color.FromArgb(20, 52, 38);
        public static readonly Color Bad = Color.FromArgb(240, 102, 98);

        static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        public static void Init()
        {
            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    Scale = Math.Max(1f, g.DpiX / 96f);
                }
            }
            catch (Exception)
            {
                Scale = 1f;
            }
        }

        public static int S(int value)
        {
            return (int)Math.Round(value * Scale);
        }

        public static float F(float value)
        {
            return value * Scale;
        }

        public static Font Font(float size, bool bold)
        {
            string key = size.ToString(System.Globalization.CultureInfo.InvariantCulture) + (bold ? "b" : "r");
            Font f;
            if (!fonts.TryGetValue(key, out f))
            {
                f = bold ? new Font("Segoe UI Semibold", size, FontStyle.Regular, GraphicsUnit.Point) : new Font("Segoe UI", size, FontStyle.Regular, GraphicsUnit.Point);
                fonts[key] = f;
            }
            return f;
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            if (d <= 0.5f)
            {
                path.AddRectangle(r);
                return path;
            }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void Smooth(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        public static void FillRound(Graphics g, Color color, RectangleF r, float radius)
        {
            using (GraphicsPath path = Round(r, radius))
            using (SolidBrush b = new SolidBrush(color))
            {
                g.FillPath(b, path);
            }
        }

        public static void DrawRound(Graphics g, Color color, RectangleF r, float radius, float width)
        {
            using (GraphicsPath path = Round(r, radius))
            using (Pen p = new Pen(color, width))
            {
                g.DrawPath(p, path);
            }
        }

        public static void DrawText(Graphics g, string text, Font font, Rectangle bounds, Color color, TextFormatFlags flags)
        {
            TextRenderer.DrawText(g, text, font, bounds, color, flags | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        }

        public static int TextWidth(string text, Font font)
        {
            return TextRenderer.MeasureText(text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine).Width;
        }

        public static void DarkScroll(Control c)
        {
            try
            {
                Win32.SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
            }
            catch (Exception)
            {
            }
        }
    }

    internal sealed class DarkColors : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.Surface; } }
        public override Color MenuBorder { get { return Theme.Border; } }
        public override Color MenuItemBorder { get { return Theme.SurfaceActive; } }
        public override Color MenuItemSelected { get { return Theme.SurfaceActive; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.SurfaceActive; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.SurfaceActive; } }
        public override Color MenuItemPressedGradientBegin { get { return Theme.SurfaceActive; } }
        public override Color MenuItemPressedGradientEnd { get { return Theme.SurfaceActive; } }
        public override Color ImageMarginGradientBegin { get { return Theme.Surface; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.Surface; } }
        public override Color ImageMarginGradientEnd { get { return Theme.Surface; } }
        public override Color SeparatorDark { get { return Theme.Border; } }
        public override Color SeparatorLight { get { return Theme.Surface; } }
        public override Color CheckBackground { get { return Theme.Surface; } }
        public override Color CheckSelectedBackground { get { return Theme.SurfaceActive; } }
        public override Color CheckPressedBackground { get { return Theme.SurfaceActive; } }
    }

    internal sealed class DarkRenderer : ToolStripProfessionalRenderer
    {
        public DarkRenderer() : base(new DarkColors())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Faint;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.Muted;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Theme.Smooth(g);
            Rectangle r = e.ImageRectangle;
            float cx = r.X + r.Width / 2f;
            float cy = r.Y + r.Height / 2f;
            float u = Math.Max(3f, r.Width / 4f);
            using (Pen p = new Pen(Theme.Accent, Math.Max(1.6f, Theme.F(1.8f))))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                g.DrawLines(p, new PointF[] { new PointF(cx - u, cy), new PointF(cx - u / 3f, cy + u * 0.7f), new PointF(cx + u, cy - u * 0.8f) });
            }
        }
    }
}
