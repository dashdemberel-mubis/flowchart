using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace AfceSharp
{
    /// <summary>Блокийн агуулгыг засах цонх (MainWindow::slotEditBlock).</summary>
    public static class EditBlockDialog
    {
        // XML-д хадгалах боломжгүй удирдлагын тэмдэгтүүдийг хасна.
        private static string Clean(string s)
        {
            return new string(s.Where(c => XmlConvert.IsXmlChar(c) || char.IsSurrogate(c)).ToArray());
        }

        /// <summary>Өөрчлөлт хийгдсэн бол true.</summary>
        public static bool Edit(IWin32Window owner, FlowDocument document, Block block)
        {
            string title;
            var fields = new List<string[]>(); // { шинж чанар, шошго }
            bool multiline = false;
            switch (block.Type)
            {
                case "process": title = "Дэд алгоритм"; fields.Add(new[] { "text", "Дэд алгоритм:" }); break;
                case "if": title = "Салаалсан"; fields.Add(new[] { "cond", "Нөхцөл:" }); break;
                case "pre": title = "Эхэндээ нөхцөлтэй давталт"; fields.Add(new[] { "cond", "Нөхцөл:" }); break;
                case "post": title = "Төгсгөлдөө нөхцөлтэй давталт"; fields.Add(new[] { "cond", "Нөхцөл:" }); break;
                case "for":
                    title = "Параметртэй давталт";
                    fields.Add(new[] { "var", "Хувьсагч:" });
                    // Файлын форматын онцлог: "to" = эхлэх утга, "from" = төгсөх утга.
                    fields.Add(new[] { "to", "Эхлэх утга:" });
                    fields.Add(new[] { "from", "Төгсөх утга:" });
                    fields.Add(new[] { "step", "Алхам:" });
                    break;
                case "assign":
                    title = "Утга олгох";
                    fields.Add(new[] { "dest", "Хувьсагч:" });
                    fields.Add(new[] { "src", "Илэрхийлэл:" });
                    break;
                case "decl":
                    title = "var - Хувьсагч зарлах";
                    fields.Add(new[] { "dtype", "Төрөл (int, double, char, bool, string):" });
                    fields.Add(new[] { "vars", "Хувьсагчийн нэрийг таслалаар тусгаарлан бичнэ үү:" });
                    break;
                case "io": title = "Оролт"; fields.Add(new[] { "vars", "Утгуудаа нэг нэг мөрөнд бичнэ үү" }); multiline = true; break;
                case "ou": title = "Гаралт"; fields.Add(new[] { "vars", "Утгуудаа нэг нэг мөрөнд бичнэ үү" }); multiline = true; break;
                default: return false;
            }

            using (var form = new Form())
            using (var table = new TableLayoutPanel())
            {
                form.Text = title;
                form.StartPosition = FormStartPosition.CenterParent;
                form.FormBorderStyle = FormBorderStyle.FixedDialog;
                form.MaximizeBox = false;
                form.MinimizeBox = false;
                form.ShowInTaskbar = false;
                form.AutoSize = true;
                form.AutoSizeMode = AutoSizeMode.GrowAndShrink;

                table.AutoSize = true;
                table.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                table.Padding = new Padding(10);
                table.ColumnCount = multiline ? 1 : 2;

                var boxes = new List<TextBox>();
                foreach (var f in fields)
                {
                    table.Controls.Add(new Label { Text = f[1], AutoSize = true, Anchor = AnchorStyles.Left });
                    var box = new TextBox { Width = 300 };
                    if (multiline)
                    {
                        box.Multiline = true;
                        box.AcceptsReturn = true;
                        box.ScrollBars = ScrollBars.Vertical;
                        box.Height = 140;
                        box.Text = string.Join("\r\n", block.Attr(f[0]).Split(','));
                    }
                    else box.Text = block.Attr(f[0]);
                    boxes.Add(box);
                    table.Controls.Add(box);
                }

                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK };
                var cancel = new Button { Text = "Буцах", DialogResult = DialogResult.Cancel };
                var buttons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Anchor = AnchorStyles.Right };
                buttons.Controls.Add(cancel);
                buttons.Controls.Add(ok);
                table.Controls.Add(buttons);
                if (!multiline) table.SetColumnSpan(buttons, 2);

                form.Controls.Add(table);
                form.AcceptButton = ok;
                form.CancelButton = cancel;
                form.ActiveControl = boxes[0];

                if (form.ShowDialog(owner) != DialogResult.OK) return false;

                var values = boxes.Select(box => multiline
                    ? string.Join(",", box.Text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    : box.Text).Select(Clean).ToList();
                bool changed = false;
                for (int i = 0; i < fields.Count; i++)
                    if (block.Attr(fields[i][0]) != values[i]) changed = true;
                if (!changed) return false;

                document.SaveUndo();
                for (int i = 0; i < fields.Count; i++) block.Attributes[fields[i][0]] = values[i];
                return true;
            }
        }
    }
}
