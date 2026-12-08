using System.Drawing;

namespace AfceSharp
{
    public class ChartStyle
    {
        public Color NormalBackground = Color.White;
        public Color NormalForeground = Color.Black;
        public Color SelectedBackground = Color.FromArgb(0, 120, 215);
        public Color SelectedForeground = Color.White;
        public float LineWidth = 2;
    }

    public enum TextMode { SingleLineCenter, WrapCenter }

    /// <summary>Дэлгэц/зураг/хэвлэлт (GDI+) болон SVG-д нэг зураглалын кодыг ашиглана.</summary>
    public interface ICanvas
    {
        /// <summary>Дараагийн дүрсүүдийн хүрээ/текстийн өнгө, дүүргэлт, зузаан.</summary>
        void SetStyle(Color stroke, Color fill, float lineWidth);
        void FillRect(RectangleF r);
        void Polyline(params PointF[] points);
        void Polygon(params PointF[] points);
        void Rectangle(RectangleF r);
        void RoundedRect(RectangleF r, float radius);
        void Circle(PointF center, float radius);
        void Text(string text, RectangleF r, TextMode mode, float fontSize);
        /// <summary>(x, y) нь текстийн суурь шугамын зүүн цэг.</summary>
        void TextAtBaseline(string text, float x, float y, float fontSize);
    }
}
