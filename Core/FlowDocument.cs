using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace AfceSharp
{
    public struct InsertionPoint
    {
        public double X, Y;
        public Block Branch;
        public int Index;
    }

    /// <summary>Баримт бичиг: блокийн мод, undo/redo, copy/paste (C++: QFlowChart-ийн өгөгдлийн хэсэг).</summary>
    public class FlowDocument
    {
        private readonly Stack<string> undo = new Stack<string>();
        private readonly Stack<string> redo = new Stack<string>();
        private string savedState;

        public Block Root { get; private set; }

        public FlowDocument() { Reset(); }

        public void Reset()
        {
            Root = new Block("algorithm");
            Root.Append(new Block("branch"));
            undo.Clear();
            redo.Clear();
            MarkSaved();
        }

        public string ToXml() { return FlowXml.Write(FlowXml.ToElement(Root), "FCC"); }

        public void Load(string xml)
        {
            var root = FlowXml.ReadDocument(xml); // алдаатай бол одоогийн баримт хэвээр үлдэнэ
            Root = root;
            undo.Clear();
            redo.Clear();
            MarkSaved();
        }

        public bool IsModified { get { return ToXml() != savedState; } }
        public void MarkSaved() { savedState = ToXml(); }

        public bool CanUndo { get { return undo.Count > 0; } }
        public bool CanRedo { get { return redo.Count > 0; } }

        /// <summary>Өөрчлөлт хийхийн ӨМНӨ дуудна.</summary>
        public void SaveUndo()
        {
            undo.Push(ToXml());
            redo.Clear();
        }

        public void Undo()
        {
            if (!CanUndo) return;
            redo.Push(ToXml());
            Root = FlowXml.ReadDocument(undo.Pop());
        }

        public void Redo()
        {
            if (!CanRedo) return;
            undo.Push(ToXml());
            Root = FlowXml.ReadDocument(redo.Pop());
        }

        public void Delete(Block block)
        {
            if (block == null) return;
            SaveUndo();
            if (block == Root)
            {
                foreach (var branch in Root.Items) branch.Clear();
            }
            else if (block.IsBranch) block.Clear();
            else block.Parent.Remove(block);
        }

        public static string CopyText(Block block)
        {
            XElement e = FlowXml.ToElement(block);
            if (block.IsBranch) e = new XElement("algorithm", e);
            else if (block.Type != "algorithm") e = new XElement("algorithm", new XElement("branch", e));
            return FlowXml.Write(e, "CFL");
        }

        /// <summary>CopyText болон багажны загвар XML-ээс блокууд уншина. Буруу бол null.</summary>
        public static List<Block> ReadFragment(string xml)
        {
            if (string.IsNullOrWhiteSpace(xml)) return null;
            try
            {
                var root = FlowXml.ReadDocument(xml);
                return root.Items[0].Items.ToList();
            }
            catch (System.Xml.XmlException) { return null; }
            catch (System.IO.InvalidDataException) { return null; }
        }

        public bool Paste(InsertionPoint point, string xml)
        {
            var blocks = ReadFragment(xml);
            if (blocks == null || blocks.Count == 0 || point.Branch == null) return false;
            SaveUndo();
            int index = point.Index;
            foreach (var b in blocks) point.Branch.Insert(index++, b);
            HoistDecls();
            return true;
        }

        // "Хувьсагч зарлах" блокууд үргэлж схемийн эхэнд (ЭХЛЭЛ-ийн дараа) байна.
        private void HoistDecls()
        {
            var main = Root.Items[0];
            var decls = new List<Block>();
            FindDecls(Root, decls);
            int pos = 0;
            foreach (var d in decls)
            {
                if (pos < main.Items.Count && main.Items[pos] == d) { pos++; continue; }
                main.Insert(pos++, d);
            }
        }

        private static void FindDecls(Block block, List<Block> list)
        {
            foreach (var item in block.Items)
            {
                if (item.Type == "decl") list.Add(item);
                else FindDecls(item, list);
            }
        }

        public List<InsertionPoint> InsertionPoints()
        {
            var list = new List<InsertionPoint>();
            Collect(Root, list);
            return list;
        }

        private static void Collect(Block block, List<InsertionPoint> list)
        {
            if (!block.IsBranch)
            {
                foreach (var item in block.Items) Collect(item, list);
                return;
            }
            double x = block.X + block.Width / 2;
            for (int i = 0; i < block.Items.Count; i++)
            {
                list.Add(new InsertionPoint { X = x, Y = block.Items[i].Y, Branch = block, Index = i });
                Collect(block.Items[i], list);
            }
            double y = block.Items.Count == 0 ? block.Y + block.Height / 2 : block.Y + block.Height;
            list.Add(new InsertionPoint { X = x, Y = y, Branch = block, Index = block.Items.Count });
        }
    }
}
