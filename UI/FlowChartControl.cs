using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AfceSharp
{
    /// <summary>Блок схемийг зурж, сонголт болон блок оруулалтыг хариуцна.</summary>
    public class FlowChartControl : Control
    {
        private double zoom = 1;
        private string insertXml;
        private List<InsertionPoint> points = new List<InsertionPoint>();
        private InsertionPoint? target;

        public FlowDocument Document { get; private set; }
        public Block Selected { get; private set; }
        public bool Inserting { get { return insertXml != null; } }
        public ChartStyle Style = new ChartStyle();

        /// <summary>Баримт, сонголт эсвэл горим өөрчлөгдсөн.</summary>
        public event EventHandler StateChanged;
        public event Action<Block> EditRequested;

        public FlowChartControl(FlowDocument document)
        {
            Document = document;
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint
                | ControlStyles.StandardClick | ControlStyles.StandardDoubleClick | ControlStyles.Selectable, true);
            Relayout();
        }

        public double Zoom
        {
            get { return zoom; }
            set { zoom = value; Relayout(); }
        }

        public void Relayout()
        {
            FlowRenderer.Layout(Document.Root, zoom);
            Size = new Size((int)Math.Ceiling(Document.Root.Width) + 1, (int)Math.Ceiling(Document.Root.Height) + 1);
            if (Inserting)
            {
                points = Document.InsertionPoints();
                target = null;
            }
            Invalidate();
        }

        private void Notify()
        {
            if (StateChanged != null) StateChanged(this, EventArgs.Empty);
        }

        /// <summary>Баримтын агуулга өөрчлөгдсөний дараа дуудна.</summary>
        public void DocumentChanged(bool clearSelection)
        {
            if (clearSelection) Selected = null;
            Relayout();
            Notify();
        }

        public void Select(Block block)
        {
            Selected = block;
            Invalidate();
            Notify();
        }

        public void BeginInsert(string xml)
        {
            if (FlowDocument.ReadFragment(xml) == null) return;
            insertXml = xml;
            points = Document.InsertionPoints();
            target = null;
            Invalidate();
            Notify();
        }

        public void CancelInsert()
        {
            if (!Inserting) return;
            insertXml = null;
            target = null;
            Invalidate();
            Notify();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            using (var canvas = new GdiCanvas(e.Graphics))
            {
                FlowRenderer.Paint(canvas, Document.Root, zoom, Style, Inserting ? null : Selected);
                if (!Inserting) return;
                float z = (float)zoom;
                canvas.SetStyle(Style.NormalForeground, Style.NormalForeground, 2 * z);
                foreach (var p in points) canvas.Circle(new PointF((float)p.X, (float)p.Y), 3 * z);
                if (target.HasValue)
                {
                    canvas.SetStyle(Style.SelectedBackground, Style.SelectedBackground, 2 * z);
                    canvas.Circle(new PointF((float)target.Value.X, (float)target.Value.Y), 7 * z);
                }
            }
        }

        private InsertionPoint? Nearest(Point mouse)
        {
            InsertionPoint? best = null;
            double bestLength = double.MaxValue;
            foreach (var p in points)
            {
                double length = (p.X - mouse.X) * (p.X - mouse.X) + (p.Y - mouse.Y) * (p.Y - mouse.Y);
                if (length < bestLength)
                {
                    bestLength = length;
                    best = p;
                }
            }
            return best;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!Inserting) return;
            target = Nearest(e.Location);
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            if (Inserting)
            {
                if (e.Button == MouseButtons.Right) { CancelInsert(); return; }
                if (e.Button != MouseButtons.Left) return;
                var point = Nearest(e.Location);
                string xml = insertXml;
                insertXml = null;
                target = null;
                if (point.HasValue && Document.Paste(point.Value, xml)) DocumentChanged(true);
                else { Invalidate(); Notify(); }
                return;
            }

            var block = Document.Root.BlockAt(e.X, e.Y);
            if (block == null) return;
            if (block == Selected && (ModifierKeys & Keys.Control) != 0)
                Select(block.Parent ?? block);
            else
                Select(block.IsBranch && block.Parent != null ? block.Parent : block);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (Inserting || e.Button != MouseButtons.Left) return;
            var block = Document.Root.BlockAt(e.X, e.Y);
            if (block != null && EditRequested != null) EditRequested(block);
        }
    }
}
