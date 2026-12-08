using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AfceSharp
{
    /// <summary>Гадны сангүйгээр SVG үүсгэнэ (QSvgGenerator-ийн оронд).</summary>
    public class SvgCanvas : ICanvas
    {
        private readonly StringBuilder body = new StringBuilder();
        private string stroke = "#000000", fill = "#ffffff";
        private float width = 1;

        public static string Render(Block root, ChartStyle style)
        {
            FlowRenderer.Layout(root, 1);
            var c = new SvgCanvas();
            FlowRenderer.Paint(c, root, 1, style, null);
            string w = N((float)Math.Ceiling(root.Width)), h = N((float)Math.Ceiling(root.Height));
            return "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"" + w + "\" height=\"" + h
                + "\" viewBox=\"0 0 " + w + " " + h + "\" font-family=\"Segoe UI, Arial, sans-serif\">\n" + c.body + "</svg>\n";
        }

        private static string N(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
        private static string Hex(Color c) { return "#" + c.R.ToString("x2") + c.G.ToString("x2") + c.B.ToString("x2"); }

        private static string Esc(string s)
        {
            var sb = new StringBuilder();
            foreach (char ch in s)
            {
                if (ch == '&') sb.Append("&amp;");
                else if (ch == '<') sb.Append("&lt;");
                else if (ch == '>') sb.Append("&gt;");
                else if (ch == '"') sb.Append("&quot;");
                else if (ch >= ' ') sb.Append(ch);
                else sb.Append(' ');
            }
            return sb.ToString();
        }

        public void SetStyle(Color strokeColor, Color fillColor, float lineWidth)
        {
            stroke = Hex(strokeColor);
            fill = Hex(fillColor);
            width = lineWidth;
        }

        private string Pen(string fillValue) { return " fill=\"" + fillValue + "\" stroke=\"" + stroke + "\" stroke-width=\"" + N(width) + "\""; }
        private static string Points(PointF[] p) { return string.Join(" ", p.Select(q => N(q.X) + "," + N(q.Y))); }
        private static string Box(RectangleF r) { return " x=\"" + N(r.X) + "\" y=\"" + N(r.Y) + "\" width=\"" + N(r.Width) + "\" height=\"" + N(r.Height) + "\""; }

        public void FillRect(RectangleF r) { body.Append("<rect" + Box(r) + " fill=\"" + fill + "\"/>\n"); }
        public void Polyline(params PointF[] p) { body.Append("<polyline points=\"" + Points(p) + "\"" + Pen("none") + "/>\n"); }
        public void Polygon(params PointF[] p) { body.Append("<polygon points=\"" + Points(p) + "\"" + Pen(fill) + "/>\n"); }
        public void Rectangle(RectangleF r) { body.Append("<rect" + Box(r) + Pen(fill) + "/>\n"); }
        public void RoundedRect(RectangleF r, float radius) { body.Append("<rect" + Box(r) + " rx=\"" + N(radius) + "\"" + Pen(fill) + "/>\n"); }
        public void Circle(PointF p, float radius) { body.Append("<circle cx=\"" + N(p.X) + "\" cy=\"" + N(p.Y) + "\" r=\"" + N(radius) + "\"" + Pen(stroke) + "/>\n"); }

        public void TextAtBaseline(string text, float x, float y, float fontSize) { Emit(text, x, y, fontSize, "start"); }

        public void Text(string text, RectangleF r, TextMode mode, float fontSize)
        {
            var lines = mode == TextMode.WrapCenter ? Wrap(text, Math.Max(1, (int)(r.Width / (fontSize * 0.55f)))) : new List<string> { text };
            float step = fontSize * 1.2f;
            float y = r.Y + r.Height / 2 - step * (lines.Count - 1) / 2 + fontSize * 0.35f;
            foreach (var line in lines)
            {
                Emit(line, r.X + r.Width / 2, y, fontSize, "middle");
                y += step;
            }
        }

        private static List<string> Wrap(string text, int max)
        {
            var lines = new List<string>();
            while (text.Length > max)
            {
                int cut = text.LastIndexOf(' ', max);
                if (cut <= 0) cut = max;
                lines.Add(text.Substring(0, cut));
                text = text.Substring(cut).TrimStart();
            }
            lines.Add(text);
            return lines;
        }

        private void Emit(string text, float x, float y, float size, string anchor)
        {
            body.Append("<text x=\"" + N(x) + "\" y=\"" + N(y) + "\" font-size=\"" + N(size) + "\" text-anchor=\"" + anchor
                + "\" fill=\"" + stroke + "\">" + Esc(text) + "</text>\n");
        }
    }
}
