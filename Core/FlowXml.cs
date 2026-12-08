using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace AfceSharp
{
    /// <summary>.fcc файл болон clipboard-ийн XML (эх программтай нийцтэй формат).</summary>
    public static class FlowXml
    {
        private const int MaxDepth = 200;
        private static readonly string[] Known =
            { "algorithm", "branch", "process", "assign", "decl", "io", "ou", "if", "pre", "post", "for" };

        public static XDocument Parse(string text)
        {
            // DOCTYPE-ийг үл тооно, гадаад эх сурвалж татахгүй.
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null };
            using (var reader = XmlReader.Create(new StringReader(text.TrimStart('﻿', ' ', '\t', '\r', '\n')), settings))
                return XDocument.Load(reader);
        }

        public static Block ReadDocument(string text)
        {
            var root = Parse(text).Root;
            if (root == null || root.Name.LocalName != "algorithm")
                throw new InvalidDataException("Блок схемийн файл биш байна (<algorithm> алга).");
            return ReadNode(root, 0);
        }

        public static Block ReadNode(XElement node, int depth)
        {
            string type = node.Name.LocalName;
            if (node.Name.NamespaceName.Length != 0 || !Known.Contains(type)) throw new InvalidDataException("Үл мэдэгдэх блок: " + type);
            if (depth > MaxDepth) throw new InvalidDataException("Блокууд хэт гүн давхарласан байна.");

            var block = new Block(type);
            foreach (var a in node.Attributes())
                if (!a.IsNamespaceDeclaration && a.Name.NamespaceName.Length == 0 && a.Name.LocalName != "type") block.Attributes[a.Name.LocalName] = a.Value;

            foreach (var child in node.Elements())
            {
                var item = ReadNode(child, depth + 1);
                bool expectBranch = type != "branch";
                if (item.IsBranch != expectBranch || item.Type == "algorithm")
                    throw new InvalidDataException("<" + type + "> дотор <" + item.Type + "> байж болохгүй.");
                block.Append(item);
            }

            int need = BranchCount(type);
            if (need >= 0 && block.Items.Count != need)
                throw new InvalidDataException("<" + type + "> блок " + need + " салаатай байх ёстой.");
            return block;
        }

        private static int BranchCount(string type)
        {
            switch (type)
            {
                case "branch": return -1;
                case "if": return 2;
                case "algorithm":
                case "pre":
                case "post":
                case "for": return 1;
                default: return 0;
            }
        }

        public static XElement ToElement(Block block)
        {
            var e = new XElement(block.Type);
            foreach (var kv in block.Attributes.OrderBy(k => k.Key, StringComparer.Ordinal))
                e.SetAttributeValue(kv.Key, kv.Value);
            foreach (var item in block.Items) e.Add(ToElement(item));
            return e;
        }

        public static string Write(XElement root, string docType)
        {
            var settings = new XmlWriterSettings { Indent = true, IndentChars = "  ", OmitXmlDeclaration = true, NewLineChars = "\n" };
            var sb = new StringBuilder();
            sb.Append("<!DOCTYPE ").Append(docType).Append(">\n");
            using (var writer = XmlWriter.Create(sb, settings))
                root.WriteTo(writer);
            sb.Append('\n');
            return sb.ToString();
        }
    }
}
