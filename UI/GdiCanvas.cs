using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace AfceSharp
{
    public sealed class GdiCanvas : ICanvas, IDisposable
    {
        private readonly Graphics g;
        private Pen pen = new Pen(Color.Black);
        private SolidBrush fill = new SolidBrush(Color.White);
        private SolidBrush ink = new SolidBrush(Color.Black);

        public GdiCanvas(Graphics graphics)
        {
            g = graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
        }

        public void SetStyle(Color stroke, Color fillColor, float lineWidth)
        {
            pen.Color = stroke;
            pen.Width = lineWidth;
            pen.LineJoin = LineJoin.Miter;
            fill.Color = fillColor;
            ink.Color = stroke;
        }

        public void FillRect(RectangleF r) { g.FillRectangle(fill, r); }
        public void Polyline(params PointF[] p) { g.DrawLines(pen, p); }

        public void Polygon(params PointF[] p)
        {
            g.FillPolygon(fill, p);
            g.DrawPolygon(pen, p);
        }

        public void Rectangle(RectangleF r)
        {
            g.FillRectangle(fill, r);
            g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
        }

        public void RoundedRect(RectangleF r, float radius)
        {
            float d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            using (var path = new GraphicsPath())
            {
                path.AddArc(r.Left, r.Top, d, d, 180, 90);
                path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
                path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
                path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }

        public void Circle(PointF c, float radius)
        {
            var r = new RectangleF(c.X - radius, c.Y - radius, radius * 2, radius * 2);
            g.FillEllipse(ink, r);
            g.DrawEllipse(pen, r);
        }

        private static Font MakeFont(float size)
        {
            return new Font(FontFamily.GenericSansSerif, Math.Max(1, size), GraphicsUnit.Pixel);
        }

        public void Text(string text, RectangleF r, TextMode mode, float fontSize)
        {
            using (var font = MakeFont(fontSize))
            using (var format = new StringFormat())
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                if (mode == TextMode.SingleLineCenter)
                {
                    format.FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip;
                    format.Trimming = StringTrimming.None;
                    // NoWrap үед урт текст хоёр тийш тэнцүү гарна.
                    g.DrawString(text, font, ink, new PointF(r.X + r.Width / 2, r.Y + r.Height / 2), format);
                }
                else g.DrawString(text, font, ink, r, format);
            }
        }

        public void TextAtBaseline(string text, float x, float y, float fontSize)
        {
            using (var font = MakeFont(fontSize))
            {
                var family = font.FontFamily;
                float ascent = font.Size * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
                g.DrawString(text, font, ink, x, y - ascent, StringFormat.GenericTypographic);
            }
        }

        public void Dispose()
        {
            pen.Dispose();
            fill.Dispose();
            ink.Dispose();
        }
    }
}
