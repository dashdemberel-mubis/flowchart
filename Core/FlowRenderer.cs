using System.Drawing;

namespace AfceSharp
{
    /// <summary>QBlock::paint-ийн хөрвүүлэлт (ГОСТ 19.003-80 хэмжээсүүд).</summary>
    public static class FlowRenderer
    {
        private const float BaseFontSize = 13;

        public static void Layout(Block root, double zoom)
        {
            root.AdjustSize(zoom);
            root.AdjustPosition(0, 0);
        }

        private static PointF P(double x, double y) { return new PointF((float)x, (float)y); }
        private static RectangleF R(double x, double y, double w, double h) { return new RectangleF((float)x, (float)y, (float)w, (float)h); }

        private static void Line(ICanvas c, double x1, double y1, double x2, double y2) { c.Polyline(P(x1, y1), P(x2, y2)); }

        private static void DownArrow(ICanvas c, double x, double y, double zoom)
        {
            double w = 6 * zoom, h = 12 * zoom;
            c.Polyline(P(x - w / 2, y - h), P(x, y));
            c.Polyline(P(x, y), P(x + w / 2, y - h));
        }

        private static void RightArrow(ICanvas c, double x, double y, double zoom)
        {
            double w = 12 * zoom, h = 6 * zoom;
            c.Polyline(P(x - w, y - h / 2), P(x, y));
            c.Polyline(P(x, y), P(x - w, y + h / 2));
        }

        /// <param name="selected">Тодруулж зурах блок (байхгүй бол null).</param>
        public static void Paint(ICanvas c, Block block, double zoom, ChartStyle st, Block selected)
        {
            double x = block.X, y = block.Y, width = block.Width, height = block.Height;
            double hc = x + width / 2;
            double a = 50 * zoom, b = 2 * a, z = zoom;
            double bottom = y + height;
            float lw = (float)(st.LineWidth * zoom);
            float font = (float)(BaseFontSize * zoom);

            bool active = selected != null && block.IsSelfOrDescendantOf(selected);
            c.SetStyle(active ? st.SelectedForeground : st.NormalForeground,
                       active ? st.SelectedBackground : st.NormalBackground, lw);
            c.FillRect(R(x, y, width, height));

            switch (block.Type)
            {
                case "branch":
                    Line(c, hc, y, hc, bottom);
                    break;

                case "algorithm":
                {
                    var body = block.Items[0];
                    var oval = R(hc - b / 2, y + lw, b, a / 2);
                    c.RoundedRect(oval, (float)(a / 4));
                    c.Text("ЭХЛЭЛ", oval, TextMode.SingleLineCenter, font);
                    Line(c, hc, y + a / 2 + lw, hc, body.Y);
                    Line(c, hc, body.Y + body.Height, hc, bottom - a / 2 - lw);
                    DownArrow(c, hc, bottom - a / 2 - lw, z);
                    oval = R(hc - b / 2, bottom - a / 2 - lw, b, a / 2);
                    c.RoundedRect(oval, (float)(a / 4));
                    c.Text("ТӨГСГӨЛ", oval, TextMode.SingleLineCenter, font);
                    break;
                }

                case "process":
                case "assign":
                case "decl":
                {
                    Line(c, hc, y - 0.5, hc, y + 16 * z);
                    DownArrow(c, hc, y + 16 * z, z);
                    var rect = R(hc - b / 2, y + 16 * z, b, a / 2);
                    c.Rectangle(rect);
                    string text = block.Type == "process" ? block.Attr("text")
                        : block.Type == "decl" ? "var " + block.Attr("vars").Replace(",", ", ") + ": " + block.Attr("dtype")
                        : block.Attr("dest") + " := " + block.Attr("src");
                    c.Text(text, R(hc - b / 2 + 4, y + 2 * z + 4, b - 8, a - 8), TextMode.WrapCenter, font);
                    Line(c, hc, y + 16 * z + a / 2, hc, bottom + 0.5);
                    break;
                }

                case "io":
                case "ou":
                {
                    Line(c, hc, y, hc, y + 16 * z);
                    DownArrow(c, hc, y + 16 * z, z);
                    c.Polygon(P(hc - b / 2 + a / 4, y + 16 * z), P(hc + b / 2 + a / 4, y + 16 * z),
                              P(hc + b / 2 - a / 4, y + 16 * z + a / 2), P(hc - b / 2 - a / 4, y + 16 * z + a / 2));
                    c.Text(block.Attr("vars"), R(hc - b / 2 + a / 4 + 4, y + 2 * z + 4, b - a / 2 - 8, a - 8), TextMode.SingleLineCenter, font);
                    Line(c, hc, y + 16 * z + a / 2, hc, bottom + 0.5);
                    break;
                }

                case "if":
                {
                    Line(c, hc, y, hc, y + 16 * z);
                    DownArrow(c, hc, y + 16 * z, z);
                    c.Polygon(P(hc - b / 2, y + 16 * z + a / 2), P(hc, y + 16 * z), P(hc + b / 2, y + 16 * z + a / 2), P(hc, y + 16 * z + a));
                    c.Text(block.Attr("cond"), R(hc - b / 2, y + 16 * z, b, a), TextMode.SingleLineCenter, font);
                    Block left = block.Items[0], right = block.Items[1];
                    double my = y + 16 * z + a / 2;
                    double lx = left.X + left.Width / 2, rx = right.X + right.Width / 2;
                    // АНХААР: эх программын шошгыг хэвээр хадгалсан (README-г үзнэ үү).
                    c.Polyline(P(hc - b / 2, my), P(lx, my), P(lx, left.Y));
                    c.TextAtBaseline("False", (float)(hc - b / 2 - 24 * z), (float)(y + 12 * z + a / 2), font);
                    c.Polyline(P(hc + b / 2, my), P(rx, my), P(rx, right.Y));
                    c.TextAtBaseline("True", (float)(hc + b / 2 + 5 * z), (float)(y + 12 * z + a / 2), font);
                    c.Polyline(P(lx, left.Y + left.Height), P(lx, bottom - 8 * z), P(rx, bottom - 8 * z), P(rx, right.Y + right.Height));
                    Line(c, hc, bottom - 8 * z, hc, bottom);
                    break;
                }

                case "pre":
                {
                    Line(c, hc, y, hc, y + 32 * z);
                    DownArrow(c, hc, y + 32 * z, z);
                    c.Polygon(P(hc - b / 2, y + 32 * z + a / 2), P(hc, y + 32 * z), P(hc + b / 2, y + 32 * z + a / 2), P(hc, y + 32 * z + a));
                    c.Text(block.Attr("cond"), R(hc - b / 2, y + 32 * z, b, a), TextMode.SingleLineCenter, font);
                    var body = block.Items[0];
                    Line(c, hc, y + 32 * z + a, hc, body.Y);
                    c.Polyline(P(hc + b / 2, y + 32 * z + a / 2), P(x + width - 5 * z, y + 32 * z + a / 2),
                               P(x + width - 5 * z, bottom - 4 * z), P(hc, bottom - 4 * z), P(hc, bottom));
                    c.TextAtBaseline("True", (float)(hc + 4 * z), (float)(y + 44 * z + a), font);
                    c.TextAtBaseline("False", (float)(hc + b / 2 + 5 * z), (float)(y + 28 * z + a / 2), font);
                    c.Polyline(P(hc, body.Y + body.Height), P(hc, bottom - 28 * z), P(x + 5 * z, bottom - 28 * z),
                               P(x + 5 * z, y + 8 * z), P(hc, y + 8 * z));
                    RightArrow(c, hc, y + 8 * z, z);
                    break;
                }

                case "post":
                {
                    Line(c, hc, y, hc, y + 16 * z);
                    var body = block.Items[0];
                    double top = body.Y + body.Height + 16 * z;
                    Line(c, hc, body.Y + body.Height, hc, top);
                    DownArrow(c, hc, top, z);
                    c.Polygon(P(hc - b / 2, top + a / 2), P(hc, top), P(hc + b / 2, top + a / 2), P(hc, top + a));
                    c.Text(block.Attr("cond"), R(hc - b / 2, top, b, a), TextMode.SingleLineCenter, font);
                    c.TextAtBaseline("True", (float)(hc - b / 2 - 24 * z), (float)(top - 4 * z + a / 2), font);
                    c.TextAtBaseline("False", (float)(hc + 4 * z), (float)(top + 16 * z + a), font);
                    c.Polyline(P(hc - b / 2, top + a / 2), P(x + 5 * z, top + a / 2), P(x + 5 * z, y + 8 * z), P(hc, y + 8 * z));
                    RightArrow(c, hc, y + 8 * z, z);
                    Line(c, hc, top + a, hc, bottom);
                    break;
                }

                case "for":
                {
                    Line(c, hc, y - 0.5, hc, y + 32 * z);
                    DownArrow(c, hc, y + 32 * z, z);
                    c.Polygon(P(hc - b / 2, y + 32 * z + a / 2), P(hc - a / 2, y + 32 * z), P(hc + a / 2, y + 32 * z),
                              P(hc + b / 2, y + 32 * z + a / 2), P(hc + a / 2, y + 32 * z + a), P(hc - a / 2, y + 32 * z + a));
                    string text = block.Attr("var") + " , " + block.Attr("to") + " , " + block.Attr("from") + " , " + block.Attr("alham");
                    c.Text(text, R(hc - b / 2, y + 32 * z, b, a), TextMode.WrapCenter, font);
                    var body = block.Items[0];
                    Line(c, hc, y + 32 * z + a, hc, body.Y);
                    c.Polyline(P(hc + b / 2, y + 32 * z + a / 2), P(x + width - 5 * z, y + 32 * z + a / 2),
                               P(x + width - 5 * z, bottom - 4 * z), P(hc, bottom - 4 * z), P(hc, bottom + 0.5));
                    c.Polyline(P(hc, body.Y + body.Height), P(hc, bottom - 28 * z), P(x + 5 * z, bottom - 28 * z),
                               P(x + 5 * z, y + 32 * z + a / 2), P(hc - b / 2, y + 32 * z + a / 2));
                    RightArrow(c, hc - b / 2, y + 32 * z + a / 2, z);
                    break;
                }
            }

            foreach (var item in block.Items) Paint(c, item, zoom, st, selected);
        }
    }
}
