using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Windows.Forms;

namespace AfceSharp
{
    public class MainForm : Form
    {
        private const string FileFilter = "Flowchart to Code Converter (*.fcc)|*.fcc";

        private readonly FlowDocument document = new FlowDocument();
        private FlowChartControl chart;
        private Panel scroll, toolsPanel, codePanel;
        private Splitter codeSplitter;
        private ComboBox codeLanguage;
        private TextBox codeText;
        private TrackBar zoomBar;
        private Label zoomLabel;
        private RadioButton arrowTool;
        private ToolStripMenuItem miNew, miOpen, miSave, miSaveAs, miExport, miExportSvg, miPrint,
            miUndo, miRedo, miCut, miCopy, miPaste, miDelete, miTools, miCode, miRun, miExit;
        private ToolStripButton tbNew, tbOpen, tbSave, tbUndo, tbRedo, tbCut, tbCopy, tbPaste;
        private string fileName = "";

        public MainForm(string openPath)
        {
            Size = new Size(1300, 750);
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            Icon = LoadIcon();
            KeyPreview = true;

            chart = new FlowChartControl(document);
            chart.Style.SelectedBackground = SystemColors.Highlight;
            chart.Style.SelectedForeground = SystemColors.HighlightText;
            chart.StateChanged += (s, e) => RefreshState();
            chart.EditRequested += block =>
            {
                if (EditBlockDialog.Edit(this, document, block)) chart.DocumentChanged(false);
            };

            BuildLayout();
            RefreshState();

            if (openPath != null) Shown += (s, e) => OpenFile(openPath);
        }

        private static Stream Resource(string name)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
        }

        private static Image LoadImage(string name)
        {
            var stream = Resource(name);
            if (stream == null) return null;
            using (stream)
            using (var image = Image.FromStream(stream))
                return new Bitmap(image);
        }

        private static Image LoadImage(string name, int size)
        {
            using (var image = LoadImage(name))
                return image == null ? null : new Bitmap(image, new Size(size, size));
        }

        private static Icon LoadIcon()
        {
            var stream = Resource("icon.ico");
            if (stream == null) return null;
            using (stream) return new Icon(stream);
        }

        private void BuildLayout()
        {
            // Төв хэсэг
            scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.White };
            scroll.Controls.Add(chart);
            scroll.MouseDown += (s, e) => { if (!chart.Inserting) chart.Select(null); };

            var zoomPanel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 34, FlowDirection = FlowDirection.RightToLeft };
            zoomBar = new TrackBar { Minimum = 10, Maximum = 500, SmallChange = 10, LargeChange = 25, Value = 100, Width = 220, TickStyle = TickStyle.None, AutoSize = false, Height = 28 };
            zoomLabel = new Label { AutoSize = true, Margin = new Padding(3, 8, 3, 0), Text = "Томруулах: 100 %" };
            zoomBar.ValueChanged += (s, e) =>
            {
                zoomLabel.Text = "Томруулах: " + zoomBar.Value + " %";
                scroll.AutoScrollPosition = Point.Empty;
                chart.Zoom = zoomBar.Value / 100.0;
            };
            zoomPanel.Controls.Add(zoomBar);
            zoomPanel.Controls.Add(zoomLabel);

            BuildToolbox();
            BuildCodePanel();

            // Dock дараалал: сүүлд нэмсэн нь түрүүлж байрлана.
            Controls.Add(scroll);
            Controls.Add(zoomPanel);
            codeSplitter = new Splitter { Dock = DockStyle.Right, Width = 5 };
            Controls.Add(codeSplitter);
            Controls.Add(codePanel);
            Controls.Add(toolsPanel);
            BuildMenus();
        }

        private void BuildToolbox()
        {
            toolsPanel = new Panel { Dock = DockStyle.Left, Width = 250, AutoScroll = true, BorderStyle = BorderStyle.FixedSingle };
            var list = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            list.Controls.Add(new Label { Text = "Блок", AutoSize = true, Margin = new Padding(6) });

            arrowTool = ToolButton(list, "Сонгох", "arrow.png", null);
            arrowTool.Checked = true;
            ToolButton(list, "Хувьсагч зарлах", "var.png", "<decl dtype=\"int\" vars=\"a,b\"/>");
            ToolButton(list, "Оролт", "io.png", "<io vars=\"n\"/>");
            ToolButton(list, "Гаралт", "case.png", "<ou vars=\"s\"/>");
            ToolButton(list, "Утга оноох", "assign.png", "<assign dest=\"k\" src=\"0\"/>");
            ToolButton(list, "Салаалалт", "if.png", "<if cond=\"x &lt; 0\"><branch/><branch/></if>");
            ToolButton(list, "Эхэндээ нөхцөлтэй давталт", "while.png", "<pre cond=\"x &lt; n\"><branch/></pre>");
            ToolButton(list, "Төгсгөлдөө нөхцөлтэй давталт", "until.png", "<post cond=\"x &lt; n\"><branch/></post>");
            ToolButton(list, "Параметртэй давталт", "for.png", "<for var=\"i\" from=\"n\" to=\"1\" alham=\"1\"><branch/></for>");
            ToolButton(list, "Дэд алгоритм", "simple.png", "<process text=\"sub()\"/>");
            toolsPanel.Controls.Add(list);
        }

        private RadioButton ToolButton(Control parent, string text, string image, string blockXml)
        {
            var button = new RadioButton
            {
                Appearance = Appearance.Button,
                Text = text,
                Image = LoadImage(image, 48),
                Width = 225,
                Height = 56,
                ImageAlign = ContentAlignment.MiddleLeft,
                TextAlign = ContentAlignment.MiddleLeft,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(3, 1, 3, 1)
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.CheckedBackColor = Color.FromArgb(204, 228, 247);
            button.Click += (s, e) =>
            {
                if (blockXml == null) chart.CancelInsert();
                else
                {
                    chart.CancelInsert();
                    button.Checked = true;
                    chart.BeginInsert("<algorithm><branch>" + blockXml + "</branch></algorithm>");
                }
            };
            parent.Controls.Add(button);
            return button;
        }

        private void BuildCodePanel()
        {
            codePanel = new Panel { Dock = DockStyle.Right, Width = 380, Padding = new Padding(6) };
            codeText = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both, Font = new Font("Consolas", 11), BackColor = Color.White };
            codeLanguage = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font(Font.FontFamily, 12) };
            codeLanguage.Items.AddRange(new object[] { "Pascal", "C", "C++", "Алгоритм хэл", "Англи бичвэр" });
            codeLanguage.SelectedIndex = 0;
            codeLanguage.SelectedIndexChanged += (s, e) => GenerateCode();
            var label = new Label { Dock = DockStyle.Top, Text = "Програмчлалын хэлээ сонгоно уу:", Height = 24 };
            codePanel.Controls.Add(codeText);
            codePanel.Controls.Add(codeLanguage);
            codePanel.Controls.Add(label);
        }

        private static ToolStripMenuItem Item(string text, Keys keys, Action action, string image = null)
        {
            var item = new ToolStripMenuItem(text, image == null ? null : LoadImage(image), (s, e) => action());
            if (keys != Keys.None) item.ShortcutKeys = keys;
            return item;
        }

        private static ToolStripButton BarButton(ToolStrip bar, ToolStripMenuItem source, Action action)
        {
            var button = new ToolStripButton(source.Text, source.Image, (s, e) => action())
            {
                TextImageRelation = TextImageRelation.ImageAboveText,
                ImageScaling = ToolStripItemImageScaling.SizeToFit
            };
            bar.Items.Add(button);
            return button;
        }

        private void BuildMenus()
        {
            miNew = Item("Шинэ", Keys.Control | Keys.N, NewFile, "new_document_32_h.png");
            miOpen = Item("Нээх...", Keys.Control | Keys.O, OpenDialog, "open_document_32_h.png");
            miSave = Item("Хадгалах", Keys.Control | Keys.S, () => Save(), "save_32_h.png");
            miSaveAs = Item("Өөрөөр хадгалах...", Keys.None, () => SaveAs());
            miExport = Item("Растер зургаар хадгалах...", Keys.None, ExportImage);
            miExportSvg = Item("Вектор зургаар хадгалах...", Keys.None, ExportSvg);
            miPrint = Item("Хэвлэх...", Keys.Control | Keys.P, Print, "print_32_h.png");
            miUndo = Item("Буцах", Keys.Control | Keys.Z, () => { document.Undo(); chart.DocumentChanged(true); }, "undo_32_h.png");
            miRedo = Item("Давтах", Keys.Control | Keys.Y, () => { document.Redo(); chart.DocumentChanged(true); }, "redo_32_h.png");
            miCut = Item("Огтлох", Keys.Control | Keys.X, () => { if (Copy()) Delete(); }, "cut_clipboard_32_h.png");
            miCopy = Item("Хуулах", Keys.Control | Keys.C, () => Copy(), "copy_clipboard_32_h.png");
            miPaste = Item("Оруулах", Keys.Control | Keys.V, Paste, "paste_clipboard_32_h.png");
            miDelete = Item("Устгах", Keys.Delete, Delete, "delete_x_32_h.png");
            miTools = Item("Багаж", Keys.F2, () => toolsPanel.Visible = miTools.Checked = !toolsPanel.Visible, "toolbar.png");
            miCode = Item("Код", Keys.F3, () => codePanel.Visible = codeSplitter.Visible = miCode.Checked = !codePanel.Visible, "source-code.png");
            miRun = Item("Ажиллуулах", Keys.F5, RunProgram);
            miRun.Image = RunIcon();
            miExit = Item("Гарах", Keys.Alt | Keys.X, Close);
            miExit.Image = ExitIcon();
            miTools.Checked = miCode.Checked = true;

            var file = new ToolStripMenuItem("Файл");
            file.DropDownItems.AddRange(new ToolStripItem[] { miNew, miOpen, new ToolStripSeparator(), miSave, miSaveAs,
                new ToolStripSeparator(), miExport, miExportSvg, new ToolStripSeparator(), miPrint, new ToolStripSeparator(),
                miExit });
            var edit = new ToolStripMenuItem("Засах");
            edit.DropDownItems.AddRange(new ToolStripItem[] { miUndo, miRedo, new ToolStripSeparator(), miCut, miCopy, miPaste,
                new ToolStripSeparator(), miDelete });
            var window = new ToolStripMenuItem("Цонх");
            window.DropDownItems.AddRange(new ToolStripItem[] { miTools, miCode });
            var run = new ToolStripMenuItem("Хэрэгжүүлэх");
            run.DropDownItems.Add(miRun);
            var help = new ToolStripMenuItem("Тусламж");
            help.DropDownItems.Add(Item("Программын тухай", Keys.F1, About));

            var menu = new MenuStrip();
            menu.Items.AddRange(new ToolStripItem[] { file, edit, window, run, help });

            var bar = new ToolStrip { ImageScalingSize = new Size(32, 32), GripStyle = ToolStripGripStyle.Hidden };
            tbNew = BarButton(bar, miNew, NewFile);
            tbOpen = BarButton(bar, miOpen, OpenDialog);
            tbSave = BarButton(bar, miSave, () => Save());
            bar.Items.Add(new ToolStripSeparator());
            tbUndo = BarButton(bar, miUndo, () => miUndo.PerformClick());
            tbRedo = BarButton(bar, miRedo, () => miRedo.PerformClick());
            bar.Items.Add(new ToolStripSeparator());
            tbCut = BarButton(bar, miCut, () => miCut.PerformClick());
            tbCopy = BarButton(bar, miCopy, () => miCopy.PerformClick());
            tbPaste = BarButton(bar, miPaste, Paste);
            bar.Items.Add(new ToolStripSeparator());
            BarButton(bar, miTools, () => miTools.PerformClick());
            BarButton(bar, miCode, () => miCode.PerformClick());
            bar.Items.Add(new ToolStripSeparator());
            BarButton(bar, miRun, RunProgram);
            bar.Items.Add(new ToolStripSeparator());
            BarButton(bar, miExit, Close);

            Controls.Add(bar);
            Controls.Add(menu);
            MainMenuStrip = menu;
        }

        private void RefreshState()
        {
            bool idle = !chart.Inserting;
            bool selected = idle && chart.Selected != null;
            if (idle) arrowTool.Checked = true;
            miNew.Enabled = tbNew.Enabled = idle;
            miOpen.Enabled = tbOpen.Enabled = idle;
            miSave.Enabled = tbSave.Enabled = idle;
            miSaveAs.Enabled = miExport.Enabled = miExportSvg.Enabled = miPrint.Enabled = idle;
            miUndo.Enabled = tbUndo.Enabled = idle && document.CanUndo;
            miRedo.Enabled = tbRedo.Enabled = idle && document.CanRedo;
            miCut.Enabled = tbCut.Enabled = selected;
            miCopy.Enabled = tbCopy.Enabled = selected;
            miDelete.Enabled = selected;
            // Clipboard-ийг энд шалгахгүй: буруу агуулгыг Paste() үл тооно.
            miPaste.Enabled = tbPaste.Enabled = idle;
            string name = fileName.Length > 0 ? Path.GetFileName(fileName) + " - " : "";
            Text = name + "Блок схем" + (document.IsModified ? " *" : "");
            GenerateCode();
        }

        private static Image RunIcon()
        {
            var bmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bmp))
            using (var brush = new SolidBrush(Color.FromArgb(46, 160, 67)))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.FillPolygon(brush, new[] { new Point(7, 3), new Point(7, 29), new Point(28, 16) });
            }
            return bmp;
        }

        private static Image ExitIcon()
        {
            var bmp = new Bitmap(32, 32);
            using (var g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(200, 40, 40), 5) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawLine(pen, 7, 7, 25, 25);
                g.DrawLine(pen, 25, 7, 7, 25);
            }
            return bmp;
        }

        private static string FindGpp()
        {
            foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
            {
                try
                {
                    string f = Path.Combine(dir.Trim(), "g++.exe");
                    if (File.Exists(f)) return f;
                }
                catch (ArgumentException) { }
            }
            foreach (var f in new[]
            {
                @"C:\Program Files (x86)\Embarcadero\Dev-Cpp\TDM-GCC-64\bin\g++.exe",
                @"C:\msys64\ucrt64\bin\g++.exe", @"C:\msys64\mingw64\bin\g++.exe", @"C:\MinGW\bin\g++.exe"
            })
                if (File.Exists(f)) return f;
            return null;
        }

        // Блок схемээс C++ код үүсгээд g++-ээр компиляцлаж, консол цонхонд ажиллуулна.
        private void RunProgram()
        {
            string gpp = FindGpp();
            if (gpp == null)
            {
                MessageBox.Show(this, "g++ компилятор олдсонгүй.", "Хэрэгжүүлэх", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string dir = Path.Combine(Path.GetTempPath(), "AfceSharpRun");
            Directory.CreateDirectory(dir);
            string src = Path.Combine(dir, "main.cpp"), exe = Path.Combine(dir, "main.exe");
            try { if (File.Exists(exe)) File.Delete(exe); }
            catch (IOException)
            {
                MessageBox.Show(this, "Програм ажиллаж байна.", "Хэрэгжүүлэх");
                return;
            }
            File.WriteAllText(src, CodeGenerator.ToCpp(FlowXml.ToElement(document.Root)), new UTF8Encoding(false));

            var cc = new System.Diagnostics.ProcessStartInfo(gpp, "\"" + src + "\" -o \"" + exe + "\"")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, WorkingDirectory = dir
            };
            string errors;
            int exit;
            Cursor = Cursors.WaitCursor;
            try
            {
                using (var proc = System.Diagnostics.Process.Start(cc))
                {
                    errors = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();
                    exit = proc.ExitCode;
                }
            }
            finally { Cursor = Cursors.Default; }
            if (exit != 0)
            {
                MessageBox.Show(this, "Хөрвүүлэхэд алдаа гарлаа.", "Хөрвүүлэлтийн алдаа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe",
                "/c \"\"" + exe + "\" & echo. & echo [Амжилттай.] & pause\"")
            { UseShellExecute = false, WorkingDirectory = dir });
        }

        private void GenerateCode()
        {
            if (codeText == null) return;
            var xml = FlowXml.ToElement(document.Root);
            string code;
            switch (codeLanguage.SelectedIndex)
            {
                case 1: code = CodeGenerator.ToC(xml); break;
                case 2: code = CodeGenerator.ToCpp(xml); break;
                case 3: code = CodeGenerator.ToAlgorithmMn(xml); break;
                case 4: code = CodeGenerator.ToAlgorithmEn(xml); break;
                default: code = CodeGenerator.ToPascal(xml); break;
            }
            code = code.Replace("\r\n", "\n").Replace("\n", "\r\n");
            if (codeText.Text != code) codeText.Text = code;
        }

        // Код бичих талбарт Ctrl+C зэрэг товч нь блокт биш, текстэд үйлчилнэ.
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (codeText.Focused && (keyData == (Keys.Control | Keys.C) || keyData == (Keys.Control | Keys.X)
                || keyData == (Keys.Control | Keys.V) || keyData == Keys.Delete))
                return false;
            if (keyData == Keys.Escape && chart.Inserting)
            {
                chart.CancelInsert();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool ConfirmDiscard()
        {
            if (!document.IsModified) return true;
            var answer = MessageBox.Show(this, "Өөрчлөлтийг хадгалах уу?", "Хадгалагдаагүй өөрчлөлт",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            if (answer == DialogResult.Yes) return Save();
            return answer == DialogResult.No;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!ConfirmDiscard()) e.Cancel = true;
            base.OnFormClosing(e);
        }

        private void NewFile()
        {
            if (!ConfirmDiscard()) return;
            document.Reset();
            fileName = "";
            chart.DocumentChanged(true);
        }

        private void OpenDialog()
        {
            if (!ConfirmDiscard()) return;
            using (var dialog = new OpenFileDialog { Filter = FileFilter, Title = "Нээх файлыг сонгоно уу" })
                if (dialog.ShowDialog(this) == DialogResult.OK) OpenFile(dialog.FileName);
        }

        private void OpenFile(string path)
        {
            if (!Try("Файлыг нээж чадсангүй шүү.", () => document.Load(File.ReadAllText(path, Encoding.UTF8)))) return;
            fileName = Path.GetFullPath(path);
            zoomBar.Value = 100;
            chart.DocumentChanged(true);
        }

        private bool Save()
        {
            return fileName.Length == 0 ? SaveAs() : SaveTo(fileName);
        }

        private bool SaveAs()
        {
            string path = AskSavePath(FileFilter, "fcc");
            return path != null && SaveTo(path);
        }

        private bool SaveTo(string path)
        {
            bool ok = Try("Хадгалж чадсангүй.", () =>
            {
                // Эхлээд түр файлд бичнэ: алдаа гарвал хуучин файл эвдрэхгүй.
                string temp = path + ".tmp";
                File.WriteAllText(temp, document.ToXml(), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            });
            if (!ok) return false;
            fileName = path;
            document.MarkSaved();
            RefreshState();
            return true;
        }

        private string AskSavePath(string filter, string extension)
        {
            using (var dialog = new SaveFileDialog { Filter = filter, DefaultExt = extension, AddExtension = true })
                return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
        }

        private bool Try(string message, Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, message + "\r\n\r\n" + ex.Message, "Алдаа", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void ExportImage()
        {
            string path = AskSavePath("PNG (*.png)|*.png|JPEG (*.jpg)|*.jpg|BMP (*.bmp)|*.bmp|GIF (*.gif)|*.gif|TIFF (*.tif)|*.tif", "png");
            if (path == null) return;
            Try("Зураг хадгалж чадсангүй.", () =>
            {
                try
                {
                    FlowRenderer.Layout(document.Root, 1);
                    using (var bitmap = new Bitmap((int)Math.Ceiling(document.Root.Width), (int)Math.Ceiling(document.Root.Height)))
                    {
                        using (var g = Graphics.FromImage(bitmap))
                        using (var canvas = new GdiCanvas(g))
                        {
                            g.Clear(Color.White);
                            FlowRenderer.Paint(canvas, document.Root, 1, new ChartStyle(), null);
                        }
                        bitmap.Save(path, FormatFor(path));
                    }
                }
                finally { chart.Relayout(); }
            });
        }

        private static ImageFormat FormatFor(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".jpg":
                case ".jpeg": return ImageFormat.Jpeg;
                case ".bmp": return ImageFormat.Bmp;
                case ".gif": return ImageFormat.Gif;
                case ".tif":
                case ".tiff": return ImageFormat.Tiff;
                default: return ImageFormat.Png;
            }
        }

        private void ExportSvg()
        {
            string path = AskSavePath("SVG (*.svg)|*.svg", "svg");
            if (path == null) return;
            Try("SVG хадгалж чадсангүй.", () =>
            {
                try { File.WriteAllText(path, SvgCanvas.Render(document.Root, new ChartStyle()), new UTF8Encoding(false)); }
                finally { chart.Relayout(); }
            });
        }

        private void Print()
        {
            using (var printDocument = new PrintDocument())
            using (var dialog = new PrintDialog { Document = printDocument, UseEXDialog = true })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                printDocument.PrintPage += (s, e) =>
                {
                    // Нэг хуудсанд багтаана.
                    FlowRenderer.Layout(document.Root, 1);
                    var page = e.MarginBounds;
                    double zoom = Math.Min(page.Width / document.Root.Width, page.Height / document.Root.Height);
                    FlowRenderer.Layout(document.Root, zoom);
                    e.Graphics.TranslateTransform(page.Left, page.Top);
                    using (var canvas = new GdiCanvas(e.Graphics))
                        FlowRenderer.Paint(canvas, document.Root, zoom, new ChartStyle(), null);
                    e.HasMorePages = false;
                };
                Try("Хэвлэж чадсангүй.", printDocument.Print);
                chart.Relayout();
            }
        }

        private bool Copy()
        {
            if (chart.Selected == null) return false;
            return Try("Clipboard руу хуулж чадсангүй.", () => Clipboard.SetText(FlowDocument.CopyText(chart.Selected)));
        }

        private void Paste()
        {
            string text = "";
            if (!Try("Clipboard уншиж чадсангүй.", () => text = Clipboard.GetText())) return;
            chart.BeginInsert(text);
        }

        private void Delete()
        {
            if (chart.Inserting || chart.Selected == null) return;
            document.Delete(chart.Selected);
            chart.DocumentChanged(true);
        }

        private void About()
        {
            MessageBox.Show(this,
                "CFL — Compiler Flowchart to Language\t\r\n\r\n"
                + "Блок схемийг зурах, хэрэгжүүлэх, программчлалын хэлүүд рүү хөрвүүлэх" + "\n\nМУБИС. Байгалийн Ухааны Сургууль, Мэдээлэл зүйн Тэнхим\n\n"
                + "\n\nCopyright 2026.All rights reserved.\r\n",
                "Блок схем");
        }
    }
}
