using System;
using System.Collections.Generic;

namespace AfceSharp
{
    /// <summary>Блок схемийн нэг зангилаа (C++: QBlock).</summary>
    public class Block
    {
        public readonly Dictionary<string, string> Attributes = new Dictionary<string, string>();
        public readonly List<Block> Items = new List<Block>();
        public Block Parent { get; private set; }
        public string Type { get; private set; }
        public bool IsBranch { get { return Type == "branch"; } }

        public double X, Y, Width, Height;
        private double topMargin, bottomMargin, leftMargin, rightMargin;

        public Block(string type) { Type = type; }

        public string Attr(string name)
        {
            string v;
            return Attributes.TryGetValue(name, out v) ? v : "";
        }

        public void Insert(int index, Block block)
        {
            if (block.Parent != null) block.Parent.Remove(block);
            if (index < 0 || index >= Items.Count) Items.Add(block);
            else Items.Insert(index, block);
            block.Parent = this;
        }

        public void Append(Block block) { Insert(-1, block); }

        public void Remove(Block block)
        {
            Items.Remove(block);
            block.Parent = null;
        }

        /// <summary>Дотор нь байгаа бүх блок, шинж чанарыг арилгана.</summary>
        public void Clear()
        {
            foreach (var item in Items) item.Parent = null;
            Items.Clear();
            Attributes.Clear();
        }

        public bool IsSelfOrDescendantOf(Block other)
        {
            for (var b = this; b != null; b = b.Parent)
                if (b == other) return true;
            return false;
        }

        public void AdjustSize(double zoom)
        {
            double clientWidth = 0, clientHeight = 0;
            if (IsBranch)
            {
                foreach (var item in Items)
                {
                    item.AdjustSize(zoom);
                    clientWidth = Math.Max(clientWidth, item.Width);
                    clientHeight += item.Height;
                }
                Width = Math.Max(clientWidth, 180 * zoom);
                Height = Math.Max(clientHeight, 16 * zoom);
                return;
            }

            foreach (var item in Items)
            {
                item.AdjustSize(zoom);
                clientHeight = Math.Max(clientHeight, item.Height);
                clientWidth += item.Width;
            }

            topMargin = 60 * zoom;
            bottomMargin = 60 * zoom;
            leftMargin = 10 * zoom;
            rightMargin = 10 * zoom;

            switch (Type)
            {
                case "algorithm":
                    topMargin = 40 * zoom; bottomMargin = 50 * zoom;
                    break;
                case "process":
                case "assign":
                case "decl":
                    topMargin = 16 * zoom; bottomMargin = 10 * zoom;
                    clientWidth = 120 * zoom; clientHeight = 30 * zoom;
                    break;
                case "io":
                case "ou":
                    topMargin = 16 * zoom; bottomMargin = 10 * zoom;
                    leftMargin = 20 * zoom; rightMargin = 20 * zoom;
                    clientWidth = 120 * zoom; clientHeight = 30 * zoom;
                    break;
                case "if":
                    topMargin = 92 * zoom; bottomMargin = 16 * zoom;
                    break;
                case "pre":
                case "for":
                    topMargin = 108 * zoom; bottomMargin = 32 * zoom;
                    break;
                case "post":
                    topMargin = 16 * zoom; bottomMargin = 96 * zoom;
                    break;
            }

            Width = leftMargin + clientWidth + rightMargin;
            Height = topMargin + clientHeight + bottomMargin;
        }

        public void AdjustPosition(double ox, double oy)
        {
            X = ox;
            Y = oy;
            if (IsBranch)
            {
                double cy = Y;
                foreach (var item in Items)
                {
                    item.AdjustPosition(ox + (Width - item.Width) / 2, cy);
                    cy += item.Height;
                }
            }
            else
            {
                double cx = X + leftMargin;
                foreach (var item in Items)
                {
                    item.AdjustPosition(cx, Y + topMargin);
                    cx += item.Width;
                }
            }
        }

        public Block BlockAt(double px, double py)
        {
            if (px < X || px > X + Width || py < Y || py > Y + Height) return null;
            foreach (var item in Items)
            {
                var found = item.BlockAt(px, py);
                if (found != null) return found;
            }
            return this;
        }
    }
}
