using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace AfceSharp
{
    /// <summary>
    /// zvcodegen.cpp-ийн яг (1:1) хөрвүүлэлт. Эх кодын гаралтын онцлог, алдааг ХЭВЭЭР хадгалсан.
    /// </summary>
    public static class CodeGenerator
    {
        private static string A(XElement e, string name, string fallback)
        {
            var a = e.Attribute(name);
            return a != null ? a.Value : fallback;
        }

        private static XElement Branch(XElement e) { return e.Element("branch"); }

        private static string Run(XElement root, System.Func<XElement, string, string> gen)
        {
            return root != null && root.Name.LocalName == "algorithm" ? gen(root, "") : "";
        }

        public static string ToPascal(XElement root) { return Run(root, (e, i) => Pascal(e, i, true, true)); }
        public static string ToAlgorithmMn(XElement root) { return Run(root, (e, i) => Mn(e, i, true, true)); }
        public static string ToAlgorithmEn(XElement root) { return Run(root, (e, i) => En(e, i, true, true)); }
        public static string ToC(XElement root) { return Run(root, C); }
        public static string ToCpp(XElement root) { return Run(root, Cpp); }

        private static string Pascal(XElement e, string ident, bool addSemicolon, bool addBeginEnd)
        {
            var code = new StringBuilder();
            switch (e.Name.LocalName)
            {
                case "algorithm":
                    code.Append(ident + "program Algorithm;\n");
                    var pv = Decls(e);
                    if (pv.Count > 0)
                    {
                        code.Append(ident + "var\n");
                        foreach (var d in pv) code.Append(ident + "  " + string.Join(", ", d.Value) + ": " + PascalType(d.Key) + ";\n");
                    }
                    if (Branch(e) != null) code.Append(Pascal(Branch(e), ident, true, true));
                    code.Append("\n");
                    break;
                case "branch":
                    if (addBeginEnd) code.Append(ident + "begin\n");
                    foreach (var c in e.Elements()) code.Append(Pascal(c, ident + "  ", true, true));
                    if (addBeginEnd)
                    {
                        code.Append(ident + "end");
                        if (addSemicolon) code.Append(";");
                    }
                    code.Append("\n");
                    break;
                case "process":
                    code.Append(ident + A(e, "text", "(* empty process *)") + ";\n");
                    break;
                case "io":
                    code.Append(ident + "ReadLn(" + A(e, "vars", "(* empty I/O operation *)") + ");\n");
                    break;
                case "ou":
                    code.Append(ident + "WriteLn(" + A(e, "vars", "(* empty I/O operation *)") + ");\n");
                    break;
                case "assign":
                    code.Append(ident + A(e, "dest", "(* no destination *)") + " := " + A(e, "src", "(* no source *)") + ";\n");
                    break;
                case "if":
                {
                    code.Append(ident + "if " + A(e, "cond", "(* no condition *)") + " then\n");
                    int i = 0;
                    foreach (var c in e.Elements())
                    {
                        if (i != 0) code.Append(ident + "else\n");
                        code.Append(Pascal(c, ident, i != 0, true));
                        i++;
                    }
                    break;
                }
                case "pre":
                    code.Append(ident + "while " + A(e, "cond", "(* no condition *)") + " do\n");
                    if (Branch(e) != null) code.Append(Pascal(Branch(e), ident, true, true));
                    break;
                case "for":
                    // Анхаар: эх файлын форматад "to" = эхлэх утга, "from" = төгсөх утга.
                    code.Append(ident + "for " + A(e, "var", "(* no variable *)") + " := " + A(e, "to", "(* no value *)")
                        + " to " + A(e, "from", "(* no value *)") + " do " + A(e, "alham", "(* no value *)") + "\n");
                    if (Branch(e) != null) code.Append(Pascal(Branch(e), ident, true, true));
                    break;
                case "post":
                    code.Append(ident + "repeat\n");
                    if (Branch(e) != null) code.Append(Pascal(Branch(e), ident, true, false));
                    code.Append(ident + "until not (" + A(e, "cond", "(* no condition *)") + ");\n");
                    break;
            }
            return code.ToString();
        }

        private static string Mn(XElement e, string ident, bool addIdent, bool addVLine)
        {
            var code = new StringBuilder();
            switch (e.Name.LocalName)
            {
                case "algorithm":
                    code.Append(ident + "Алгоритм\n" + ident + "Эхлэл");
                    if (Branch(e) != null) code.Append(Mn(Branch(e), ident, true, true));
                    code.Append("\n" + ident + "Төгсгөл\n");
                    break;
                case "branch":
                    foreach (var c in e.Elements())
                        code.Append(Mn(c, addIdent ? ident + (addVLine ? " " : "  ") : ident, true, true));
                    break;
                case "process":
                    code.Append("\n" + ident + A(e, "text", "(* empty process *)"));
                    break;
                case "decl":
                    code.Append("\n" + ident + "var " + A(e, "vars", "") + ": " + A(e, "dtype", "int") + ";");
                    break;
                case "io":
                    code.Append("\n" + ident + "оруул " + A(e, "vars", "(* empty I/O operation *)") + ";");
                    break;
                case "ou":
                    code.Append("\n" + ident + "гарга " + A(e, "vars", "(* empty I/O operation *)") + ";");
                    break;
                case "assign":
                    code.Append("\n" + ident + A(e, "dest", "(* no destination *)") + " := " + A(e, "src", "(* no source *)"));
                    break;
                case "if":
                {
                    code.Append("\n" + ident + " Хэрвээ " + A(e, "cond", "(* no condition *)") + "\n" + ident + " бол");
                    int i = 0;
                    foreach (var c in e.Elements())
                    {
                        if (i != 0) code.Append("\n" + ident + " үгүй бол");
                        code.Append(Mn(c, ident + " ", true, false));
                        i++;
                    }
                    break;
                }
                case "pre":
                    code.Append("\n" + ident + A(e, "cond", "(* no condition *)") + " болтол давт " + "\n  { ");
                    if (Branch(e) != null) code.Append(Mn(Branch(e), ident, true, true));
                    code.Append("\n" + ident + " };");
                    break;
                case "for":
                {
                    string v = A(e, "var", "(* no variable *)");
                    code.Append("\n" + ident + "эхн_утга " + v + " := " + A(e, "to", "(* no value *)") + " \n эцс_утга "
                        + A(e, "from", "(* no value *)") + "\n бол_давт " + v + " ++ ");
                    if (Branch(e) != null) code.Append(Mn(Branch(e), ident, true, true));
                    code.Append(ident);
                    break;
                }
                case "post":
                    if (Branch(e) != null)
                    {
                        code.Append(Mn(Branch(e), ident, false, true));
                        code.Append("\nДавт\n { \n" + ident);
                        code.Append("\n" + ident + " };\n " + A(e, "cond", "(* no condition *)") + " " + "болтол");
                        code.Append(Mn(Branch(e), ident, false, true));
                    }
                    break;
            }
            return code.ToString();
        }

        private static string En(XElement e, string ident, bool addIdent, bool addVLine)
        {
            var code = new StringBuilder();
            switch (e.Name.LocalName)
            {
                case "algorithm":
                    code.Append(ident + "Algorithm " + ident + "Name");
                    if (Branch(e) != null) code.Append(En(Branch(e), ident, true, true));
                    code.Append("\n" + ident + "End\n");
                    break;
                case "branch":
                    foreach (var c in e.Elements())
                        code.Append(En(c, addIdent ? ident + (addVLine ? " " : "  ") : ident, true, true));
                    break;
                case "process":
                    code.Append("\n" + ident + A(e, "text", "(* empty process *)"));
                    break;
                case "decl":
                    code.Append("\n" + ident + "var " + A(e, "vars", "") + ": " + A(e, "dtype", "int") + ";");
                    break;
                case "io":
                    code.Append("\n" + ident + "input (" + A(e, "vars", "(* empty I/O operation *)") + ");");
                    break;
                case "ou":
                    code.Append("\n" + ident + "output (" + A(e, "vars", "(* empty I/O operation *)") + ");");
                    break;
                case "assign":
                    code.Append("\n" + ident + A(e, "dest", "(* no destination *)") + " := " + A(e, "src", "(* no source *)"));
                    break;
                case "if":
                {
                    code.Append("\n" + ident + " If (" + A(e, "cond", "(* no condition *)") + ")\n" + ident + " then");
                    int i = 0;
                    foreach (var c in e.Elements())
                    {
                        if (i != 0) code.Append("\n" + ident + " endif");
                        code.Append(En(c, ident + " ", true, false));
                        i++;
                    }
                    break;
                }
                case "pre":
                    code.Append("\nWhile" + ident + A(e, "cond", "(* no condition *)") + " do");
                    if (Branch(e) != null) code.Append(En(Branch(e), ident, true, true));
                    code.Append(ident + "\nendwhile");
                    break;
                case "for":
                    code.Append("\n" + ident + "for " + A(e, "var", "(* no variable *)") + " = " + A(e, "to", "(* no value *)")
                        + ", " + A(e, "from", "(* no value *)") + ", " + A(e, "alham", "(* no value *)") + " do");
                    if (Branch(e) != null) code.Append(En(Branch(e), ident, true, true));
                    code.Append("\nendfor" + ident);
                    break;
                case "post":
                    code.Append(ident + "\ndo");
                    if (Branch(e) != null) code.Append(En(Branch(e), ident, true, true));
                    code.Append(ident + "\nwhile " + A(e, "cond", "/* no condition */") + "\n");
                    break;
            }
            return code.ToString();
        }

        private static string C(XElement e, string ident)
        {
            var code = new StringBuilder();
            switch (e.Name.LocalName)
            {
                case "algorithm":
                    code.Append(ident + "#include <stdio.h>\n" + "void main()\n{\n");
                    foreach (var d in Decls(e)) code.Append(ident + "  " + CType(d.Key) + " " + string.Join(", ", d.Value) + ";\n");
                    if (Branch(e) != null)
                        foreach (var c in Branch(e).Elements()) code.Append(C(c, ident + "  "));
                    code.Append("}\n");
                    break;
                case "branch":
                    code.Append(ident + "{\n");
                    foreach (var c in e.Elements()) code.Append(C(c, ident + "  "));
                    code.Append(ident + "}\n");
                    break;
                case "process":
                    code.Append(ident + A(e, "text", "/* empty process */") + ";\n");
                    break;
                case "io":
                    code.Append(ident + "scanf(\"%d\",&" + A(e, "vars", "/* empty I/O operation */") + ");\n");
                    break;
                case "ou":
                    code.Append(ident + "printf(\"%d\"," + A(e, "vars", "/* empty I/O operation */") + ");\n");
                    break;
                case "assign":
                    code.Append(ident + A(e, "dest", "/* no destination */") + " = " + A(e, "src", "/* no source */") + ";\n");
                    break;
                case "if":
                {
                    code.Append(ident + "if (" + A(e, "cond", "/* no condition */") + ")\n");
                    int i = 0;
                    foreach (var c in e.Elements())
                    {
                        if (i != 0) code.Append(ident + "else\n");
                        code.Append(C(c, ident));
                        i++;
                    }
                    break;
                }
                case "pre":
                    code.Append(ident + "while (" + A(e, "cond", "/* no condition */") + ")\n");
                    if (Branch(e) != null) code.Append(C(Branch(e), ident));
                    break;
                case "for":
                {
                    string v = A(e, "var", "/* no variable */");
                    code.Append(ident + "for(" + v + " = " + A(e, "to", "/* no value */") + "; " + v + " <= "
                        + A(e, "from", "/* no value */") + "; " + v + " += " + A(e, "alham", "/* no value */") + ")\n");
                    if (Branch(e) != null) code.Append(C(Branch(e), ident));
                    break;
                }
                case "post":
                    code.Append(ident + "do\n");
                    if (Branch(e) != null) code.Append(C(Branch(e), ident));
                    code.Append(ident + "while (" + A(e, "cond", "/* no condition */") + ");\n");
                    break;
            }
            return code.ToString();
        }

        // ---- C++ ----
        private static readonly System.Text.RegularExpressions.Regex IdentRx =
            new System.Text.RegularExpressions.Regex(@"^[A-Za-z_]\w*$");

        private static string[] SplitVars(string vars)
        {
            return vars.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0).ToArray();
        }

        // Блок схемийн нөхцөлийг C++ илэрхийлэл болгоно: = -> ==, <> -> !=, and/or/not/mod/div.
        private static string CppExpr(string s)
        {
            s = System.Text.RegularExpressions.Regex.Replace(s, @"<>", "!=");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"(?<![<>!=])=(?!=)", "==");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"and", "&&", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"or", "||", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"not", "!", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"mod", "%", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            s = System.Text.RegularExpressions.Regex.Replace(s, @"div", "/", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            return s;
        }

        private static System.Collections.Generic.List<string> CppVariables(XElement root)
        {
            var list = new System.Collections.Generic.List<string>();
            System.Action<string> add = n =>
            {
                if (IdentRx.IsMatch(n) && !list.Contains(n)) list.Add(n);
            };
            foreach (var x in root.Descendants())
            {
                switch (x.Name.LocalName)
                {
                    case "io": foreach (var v in SplitVars(A(x, "vars", ""))) add(v); break;
                    case "assign": add(A(x, "dest", "").Trim()); break;
                    case "for": add(A(x, "var", "").Trim()); break;
                }
            }
            return list;
        }

        // Хувьсагчийн зарлал: "хувьсагч зарлах" блокуудын төрлөөр бүлэглэнэ. Зарлаагүй
        // хувьсагчийг (оролт, утга оноолт, давталт) автоматаар int гэж нэмнэ.
        private static System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.List<string>>> Decls(XElement root)
        {
            var groups = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.List<string>>>();
            var declared = new System.Collections.Generic.HashSet<string>();
            System.Action<string, string> add = (type, name) =>
            {
                if (!IdentRx.IsMatch(name) || !declared.Add(name)) return;
                var g = groups.FirstOrDefault(x => x.Key == type);
                if (g.Value == null)
                {
                    g = new System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.List<string>>(type, new System.Collections.Generic.List<string>());
                    groups.Add(g);
                }
                g.Value.Add(name);
            };
            foreach (var d in root.Descendants("decl"))
            {
                string type = A(d, "dtype", "int").Trim();
                if (type.Length == 0) type = "int";
                foreach (var n in SplitVars(A(d, "vars", ""))) add(type, n);
            }
            foreach (var n in CppVariables(root)) add("int", n);
            return groups;
        }

        private static string PascalType(string t)
        {
            switch (t.ToLowerInvariant())
            {
                case "int": return "integer";
                case "double": case "float": return "real";
                case "bool": return "boolean";
                default: return t;
            }
        }

        private static string CType(string t) { return t == "bool" ? "int" : t; }

        private static string Cpp(XElement e, string ident)
        {
            var code = new StringBuilder();
            switch (e.Name.LocalName)
            {
                case "algorithm":
                {
                    code.Append(ident + "#include <iostream>\n" + "#include <string>\n" + "using namespace std;\n\n" + "int main()\n{\n");
                    foreach (var d in Decls(e)) code.Append(ident + "  " + d.Key + " " + string.Join(", ", d.Value) + ";\n");
                    if (Branch(e) != null)
                        foreach (var c in Branch(e).Elements()) code.Append(Cpp(c, ident + "  "));
                    code.Append(ident + "  return 0;\n}\n");
                    break;
                }
                case "branch":
                    code.Append(ident + "{\n");
                    foreach (var c in e.Elements()) code.Append(Cpp(c, ident + "  "));
                    code.Append(ident + "}\n");
                    break;
                case "process":
                    code.Append(ident + A(e, "text", "/* empty process */") + ";\n");
                    break;
                case "io":
                {
                    var vs = SplitVars(A(e, "vars", ""));
                    if (vs.Length == 0) code.Append(ident + "/* empty I/O operation */\n");
                    else code.Append(ident + "cin >> " + string.Join(" >> ", vs) + ";\n");
                    break;
                }
                case "ou":
                {
                    var vs = SplitVars(A(e, "vars", ""));
                    if (vs.Length == 0) code.Append(ident + "/* empty I/O operation */\n");
                    else code.Append(ident + "cout << " + string.Join(" << \" \" << ", vs) + " << endl;\n");
                    break;
                }
                case "assign":
                    code.Append(ident + A(e, "dest", "/* no destination */") + " = " + A(e, "src", "/* no source */") + ";\n");
                    break;
                case "if":
                {
                    // Зурагт зүүн салаа = False, баруун салаа = True. Кодод ч үүнийг баримтална.
                    var branches = e.Elements().ToList();
                    XElement falseB = branches.Count > 0 ? branches[0] : null;
                    XElement trueB = branches.Count > 1 ? branches[1] : null;
                    bool trueEmpty = trueB == null || !trueB.HasElements;
                    bool falseEmpty = falseB == null || !falseB.HasElements;
                    string cond = CppExpr(A(e, "cond", "/* no condition */"));
                    if (trueEmpty && !falseEmpty)
                    {
                        code.Append(ident + "if (!(" + cond + "))\n");
                        code.Append(Cpp(falseB, ident));
                    }
                    else
                    {
                        code.Append(ident + "if (" + cond + ")\n");
                        code.Append(trueB != null ? Cpp(trueB, ident) : ident + "{\n" + ident + "}\n");
                        if (!falseEmpty)
                        {
                            code.Append(ident + "else\n");
                            code.Append(Cpp(falseB, ident));
                        }
                    }
                    break;
                }
                case "pre":
                    code.Append(ident + "while (" + CppExpr(A(e, "cond", "/* no condition */")) + ")\n");
                    if (Branch(e) != null) code.Append(Cpp(Branch(e), ident));
                    break;
                case "for":
                {
                    string v = A(e, "var", "/* no variable */");
                    string step = A(e, "alham", "1");
                    string op = step.Trim().StartsWith("-") ? " >= " : " <= ";
                    // Анхаар: .fcc дээр "to" = эхлэх утга, "from" = төгсөх утга.
                    code.Append(ident + "for (" + v + " = " + A(e, "to", "/* no value */") + "; " + v + op
                        + A(e, "from", "/* no value */") + "; " + v + " += " + step + ")\n");
                    if (Branch(e) != null) code.Append(Cpp(Branch(e), ident));
                    break;
                }
                case "post":
                    code.Append(ident + "do\n");
                    if (Branch(e) != null) code.Append(Cpp(Branch(e), ident));
                    code.Append(ident + "while (" + CppExpr(A(e, "cond", "/* no condition */")) + ");\n");
                    break;
            }
            return code.ToString();
        }
    }
}
