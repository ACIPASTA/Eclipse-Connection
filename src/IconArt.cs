using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace EclipseConnection
{
    internal static class IconArt
    {
        public static Bitmap Render(int size, bool active)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);
                float s = size;
                float pad = Math.Max(0.5f, s * 0.04f);
                RectangleF sun = new RectangleF(pad, pad, s - pad * 2, s - pad * 2);
                Color inner = active ? Color.FromArgb(255, 226, 150) : Color.FromArgb(206, 210, 218);
                Color outer = active ? Color.FromArgb(240, 150, 30) : Color.FromArgb(112, 118, 130);
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddEllipse(sun);
                    using (PathGradientBrush brush = new PathGradientBrush(path))
                    {
                        brush.CenterPoint = new PointF(sun.Right - sun.Width * 0.28f, sun.Bottom - sun.Height * 0.28f);
                        brush.CenterColor = inner;
                        brush.SurroundColors = new Color[] { outer };
                        g.FillEllipse(brush, sun);
                    }
                }
                float radius = sun.Width / 2f;
                float moonRadius = radius * 0.79f;
                float shift = radius * 0.15f;
                float cx = sun.X + radius;
                float cy = sun.Y + radius;
                RectangleF moon = new RectangleF(cx - shift - moonRadius, cy - shift - moonRadius, moonRadius * 2, moonRadius * 2);
                using (SolidBrush brush = new SolidBrush(Color.FromArgb(255, 13, 14, 19)))
                {
                    g.FillEllipse(brush, moon);
                }
                if (active && size >= 20)
                {
                    float diagonal = (float)Math.Sqrt(2.0);
                    float mid = (radius + moonRadius - shift * diagonal) / 2f;
                    float px = cx + mid / diagonal;
                    float py = cy + mid / diagonal;
                    float d = radius * 0.26f;
                    using (SolidBrush brush = new SolidBrush(Color.FromArgb(230, 255, 251, 236)))
                    {
                        g.FillEllipse(brush, px - d / 2, py - d / 2, d, d);
                    }
                }
            }
            return bmp;
        }

        public static byte[] BuildIco(IList<Bitmap> frames)
        {
            List<byte[]> images = new List<byte[]>();
            foreach (Bitmap f in frames) images.Add(f.Width >= 128 ? Png(f) : Dib(f));
            using (MemoryStream ms = new MemoryStream())
            {
                BinaryWriter w = new BinaryWriter(ms);
                w.Write((short)0);
                w.Write((short)1);
                w.Write((short)frames.Count);
                int offset = 6 + 16 * frames.Count;
                for (int i = 0; i < frames.Count; i++)
                {
                    Bitmap f = frames[i];
                    w.Write((byte)(f.Width >= 256 ? 0 : f.Width));
                    w.Write((byte)(f.Height >= 256 ? 0 : f.Height));
                    w.Write((byte)0);
                    w.Write((byte)0);
                    w.Write((short)1);
                    w.Write((short)32);
                    w.Write(images[i].Length);
                    w.Write(offset);
                    offset += images[i].Length;
                }
                foreach (byte[] img in images) w.Write(img);
                w.Flush();
                return ms.ToArray();
            }
        }

        static byte[] Png(Bitmap b)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                b.Save(ms, ImageFormat.Png);
                return ms.ToArray();
            }
        }

        static byte[] Dib(Bitmap b)
        {
            int w = b.Width;
            int h = b.Height;
            int maskStride = ((w + 31) / 32) * 4;
            BitmapData data = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            int stride = data.Stride;
            byte[] px = new byte[stride * h];
            Marshal.Copy(data.Scan0, px, 0, px.Length);
            b.UnlockBits(data);
            using (MemoryStream ms = new MemoryStream())
            {
                BinaryWriter wr = new BinaryWriter(ms);
                wr.Write(40);
                wr.Write(w);
                wr.Write(h * 2);
                wr.Write((short)1);
                wr.Write((short)32);
                wr.Write(0);
                wr.Write(w * h * 4 + maskStride * h);
                wr.Write(0);
                wr.Write(0);
                wr.Write(0);
                wr.Write(0);
                for (int y = h - 1; y >= 0; y--) wr.Write(px, y * stride, w * 4);
                byte[] mask = new byte[maskStride * h];
                for (int y = 0; y < h; y++)
                {
                    int row = h - 1 - y;
                    for (int x = 0; x < w; x++)
                    {
                        if (px[y * stride + x * 4 + 3] == 0) mask[row * maskStride + x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }
                wr.Write(mask);
                wr.Flush();
                return ms.ToArray();
            }
        }

        public static Icon Make(int size, bool active)
        {
            using (Bitmap b = Render(size, active))
            {
                byte[] ico = BuildIco(new Bitmap[] { b });
                using (MemoryStream ms = new MemoryStream(ico))
                {
                    return new Icon(ms, new Size(size, size));
                }
            }
        }

        public static Icon AppIcon()
        {
            try
            {
                Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("EclipseConnection.eclipse.ico");
                if (s != null)
                {
                    using (s)
                    {
                        return new Icon(s);
                    }
                }
            }
            catch (Exception)
            {
            }
            return Make(32, true);
        }

        public static void WriteIcoFile(string path)
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            List<Bitmap> frames = new List<Bitmap>();
            try
            {
                foreach (int s in sizes) frames.Add(Render(s, true));
                File.WriteAllBytes(path, BuildIco(frames));
            }
            finally
            {
                foreach (Bitmap b in frames) b.Dispose();
            }
        }
    }
}
