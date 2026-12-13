using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Xml.Linq;

namespace NIR
{
    /// <summary>
    /// Конвертер .docx → HTML для просмотра «как в Word».
    /// Таблицы: сетка колонок, colspan/rowspan, поля ячеек, границы.
    /// </summary>
    public static class DocxHtmlConverter
    {
        private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
        private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
        private static readonly XNamespace WP = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";
        private static readonly XNamespace PR = "http://schemas.openxmlformats.org/package/2006/relationships";

        public static string ConvertToHtml(string path)
        {
            using ZipArchive zip = ZipFile.OpenRead(path);

            XElement doc = LoadXml(zip, "word/document.xml")
                ?? throw new InvalidOperationException("Файл не похож на .docx: нет word/document.xml.");
            XElement stylesRoot = LoadXml(zip, "word/styles.xml");
            XElement relsRoot = LoadXml(zip, "word/_rels/document.xml.rels");

            XElement body = doc.Element(W + "body")
                ?? throw new InvalidOperationException("В документе нет тела.");

            var ctx = new ConversionContext(zip, stylesRoot, relsRoot);

            var html = new StringBuilder();
            foreach (XElement el in body.Elements())
                html.Append(ctx.RenderBlock(el));

            return WrapPage(html.ToString(), body.Element(W + "sectPr"));
        }

        private static XElement LoadXml(ZipArchive zip, string entryName)
        {
            ZipArchiveEntry entry = zip.GetEntry(entryName);
            if (entry == null) return null;
            using Stream s = entry.Open();
            return XDocument.Load(s).Root;
        }

        // «Лист» с реальным размером страницы и полями из sectPr
        private static string WrapPage(string content, XElement sectPr)
        {
            XElement pgSz = sectPr?.Element(W + "pgSz");
            XElement pgMar = sectPr?.Element(W + "pgMar");

            double w = NumAttr(pgSz, W + "w", 11906);      // A4 по умолчанию, twips
            double h = NumAttr(pgSz, W + "h", 16838);
            double left = NumAttr(pgMar, W + "left", 1701);
            double right = NumAttr(pgMar, W + "right", 850);
            double top = NumAttr(pgMar, W + "top", 1134);
            double bottom = NumAttr(pgMar, W + "bottom", 1134);

            return $@"<!DOCTYPE html>
<html><head><meta charset=""utf-8""/>
<style>
  body {{ background:#d8d8d8; margin:0; padding:24px 0; }}
  .page {{ width:{Px(w)}; min-height:{Px(h)}; margin:0 auto; background:#fff;
          padding:{Px(top)} {Px(right)} {Px(bottom)} {Px(left)}; box-sizing:border-box;
          box-shadow:0 2px 14px rgba(0,0,0,.4);
          font-family:'Times New Roman',serif; font-size:14pt; color:#000; }}
  p {{ margin:0; white-space:pre-wrap; }}
  img {{ max-width:100%; }}
</style></head>
<body><div class=""page"">{content}</div></body></html>";
        }

        // ---------- Общие помощники ----------

        private static double Num(XAttribute a) =>
            double.TryParse((string)a, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0;

        private static double NumAttr(XElement el, XName name, double fallback)
        {
            double v = Num(el?.Attribute(name));
            return v > 0 ? v : fallback;
        }

        // twips (1/20 пункта) → px: 1 px = 15 twips
        private static string Px(double twips) =>
            (twips / 15.0).ToString("0.##", CultureInfo.InvariantCulture) + "px";

        private static string Val(XElement el) => (string)el?.Attribute(W + "val");

        private static bool IsOn(XElement el)
        {
            if (el == null) return false;
            string v = (string)el.Attribute(W + "val");
            return v == null || (v != "0" && v != "false" && v != "off");
        }

        private sealed class ConversionContext
        {
            private readonly ZipArchive _zip;
            private readonly Dictionary<string, XElement> _styles;
            private readonly Dictionary<string, string> _rels;
            private readonly XElement _docDefaults;

            public ConversionContext(ZipArchive zip, XElement stylesRoot, XElement relsRoot)
            {
                _zip = zip;
                _styles = stylesRoot?.Elements(W + "style")
                    .Where(s => s.Attribute(W + "styleId") != null)
                    .ToDictionary(s => (string)s.Attribute(W + "styleId"), s => s)
                    ?? new Dictionary<string, XElement>();
                _rels = relsRoot?.Elements(PR + "Relationship")
                    .Where(e => e.Attribute("Id") != null)
                    .ToDictionary(e => (string)e.Attribute("Id"), e => (string)e.Attribute("Target"))
                    ?? new Dictionary<string, string>();
                _docDefaults = stylesRoot?.Element(W + "docDefaults");
            }

            public string RenderBlock(XElement el)
            {
                if (el.Name == W + "p") return RenderParagraph(el);
                if (el.Name == W + "tbl") return RenderTable(el);
                return "";
            }

            // ---------- Абзацы ----------

            private string RenderParagraph(XElement p)
            {
                XElement pPr = EffectivePPr(p);
                string css = ParagraphCss(pPr);

                var content = new StringBuilder();
                foreach (XElement child in p.Elements())
                {
                    if (child.Name == W + "r")
                        content.Append(RenderRun(child, pPr));
                    else if (child.Name == W + "hyperlink")
                        foreach (XElement r in child.Elements(W + "r"))
                            content.Append(RenderRun(r, pPr));
                }
                if (content.Length == 0) content.Append("&nbsp;");

                return $"<p style=\"{css}\">{content}</p>\n";
            }

            private string ParagraphCss(XElement pPr)
            {
                var css = new StringBuilder();

                string align = Val(pPr.Element(W + "jc")) switch
                {
                    "center" => "center",
                    "right" or "end" => "right",
                    "both" or "distribute" => "justify",
                    _ => null
                };
                if (align != null) css.Append($"text-align:{align};");

                XElement ind = pPr.Element(W + "ind");
                if (ind != null)
                {
                    double left = Num(ind.Attribute(W + "left"));
                    double right = Num(ind.Attribute(W + "right"));
                    double first = Num(ind.Attribute(W + "firstLine"));
                    double hanging = Num(ind.Attribute(W + "hanging"));
                    if (left > 0) css.Append($"margin-left:{Px(left)};");
                    if (right > 0) css.Append($"margin-right:{Px(right)};");
                    if (first > 0) css.Append($"text-indent:{Px(first)};");
                    else if (hanging > 0) css.Append($"text-indent:-{Px(hanging)};");
                }

                XElement spacing = pPr.Element(W + "spacing");
                if (spacing != null)
                {
                    double before = Num(spacing.Attribute(W + "before"));
                    double after = Num(spacing.Attribute(W + "after"));
                    if (before > 0) css.Append($"margin-top:{Px(before)};");
                    if (after > 0) css.Append($"margin-bottom:{Px(after)};");

                    double line = Num(spacing.Attribute(W + "line"));
                    string rule = (string)spacing.Attribute(W + "lineRule");
                    if (line > 0 && (rule == null || rule == "auto"))
                        css.Append($"line-height:{(line / 240.0).ToString("0.##", CultureInfo.InvariantCulture)};");
                }

                return css.ToString();
            }

            // ---------- Runs ----------

            private string RenderRun(XElement r, XElement pPr)
            {
                string css = RunCss(EffectiveRPr(r, pPr));
                var sb = new StringBuilder();
                bool styled = css.Length > 0;
                if (styled) sb.Append($"<span style=\"{css}\">");

                foreach (XElement child in r.Elements())
                {
                    if (child.Name == W + "t") sb.Append(WebUtility.HtmlEncode(child.Value));
                    else if (child.Name == W + "tab") sb.Append("&emsp;&emsp;");
                    else if (child.Name == W + "br" || child.Name == W + "cr") sb.Append("<br/>");
                    else if (child.Name == W + "drawing") sb.Append(RenderImage(child));
                }

                if (styled) sb.Append("</span>");
                return sb.ToString();
            }

            private string RunCss(XElement rPr)
            {
                var css = new StringBuilder();

                if (IsOn(rPr.Element(W + "b"))) css.Append("font-weight:bold;");
                if (IsOn(rPr.Element(W + "i"))) css.Append("font-style:italic;");

                var decorations = new List<string>();
                XElement u = rPr.Element(W + "u");
                if (u != null && (string)u.Attribute(W + "val") != "none") decorations.Add("underline");
                if (IsOn(rPr.Element(W + "strike"))) decorations.Add("line-through");
                if (decorations.Count > 0) css.Append($"text-decoration:{string.Join(" ", decorations)};");

                double halfPt = Num(rPr.Element(W + "sz")?.Attribute(W + "val"));
                if (halfPt > 0)
                    css.Append($"font-size:{(halfPt / 2.0).ToString("0.#", CultureInfo.InvariantCulture)}pt;");

                string color = (string)rPr.Element(W + "color")?.Attribute(W + "val");
                if (!string.IsNullOrEmpty(color) && color != "auto") css.Append($"color:#{color};");

                string font = (string)rPr.Element(W + "rFonts")?.Attribute(W + "ascii");
                if (!string.IsNullOrEmpty(font)) css.Append($"font-family:'{font}',serif;");

                string va = (string)rPr.Element(W + "vertAlign")?.Attribute(W + "val");
                if (va == "superscript") css.Append("vertical-align:super;font-size:smaller;");
                else if (va == "subscript") css.Append("vertical-align:sub;font-size:smaller;");

                return css.ToString();
            }

            // ---------- Таблицы ----------

            private sealed class TableCell
            {
                public XElement Element { get; set; }
                public int Col { get; set; }
                public int ColSpan { get; set; }
                public int RowSpan { get; set; }
                public string VMerge { get; set; }
            }

            private string RenderTable(XElement tbl)
            {
                XElement tblPr = tbl.Element(W + "tblPr");
                List<XElement> rows = tbl.Elements(W + "tr").ToList();

                // 1. Сетка колонок — главный источник ширин (как в Word)
                var columns = new List<double>();
                XElement grid = tbl.Element(W + "tblGrid");
                if (grid != null)
                    foreach (XElement gc in grid.Elements(W + "gridCol"))
                        columns.Add(Num(gc.Attribute(W + "w")));

                if (columns.Count == 0 || columns.All(c => c <= 0))
                {
                    columns.Clear();
                    IEnumerable<XElement> firstRowCells =
                        rows.FirstOrDefault()?.Elements(W + "tc") ?? Enumerable.Empty<XElement>();
                    foreach (XElement tc in firstRowCells)
                    {
                        int span = GridSpan(tc);
                        double w = Num(tc.Element(W + "tcPr")?.Element(W + "tcW")?.Attribute(W + "w"));
                        for (int i = 0; i < span; i++) columns.Add(w / span);
                    }
                }
                if (columns.Count == 0) columns.Add(2000);

                // 2. Раскладываем ячейки по колонкам.
                //    Word пишет ВСЕ ячейки строки, в том числе пустые vMerge-continue,
                //    поэтому позиция = сумма gridSpan слева направо.
                var cells = new List<List<TableCell>>();
                foreach (XElement tr in rows)
                {
                    var line = new List<TableCell>();
                    int col = 0;
                    foreach (XElement tc in tr.Elements(W + "tc"))
                    {
                        int span = GridSpan(tc);
                        line.Add(new TableCell
                        {
                            Element = tc,
                            Col = col,
                            ColSpan = span,
                            RowSpan = 1,
                            VMerge = VMergeVal(tc)
                        });
                        col += span;
                    }
                    cells.Add(line);
                }

                // 3. rowspan: от restart вниз, пока идут continue в той же колонке
                for (int r = 0; r < cells.Count; r++)
                    foreach (TableCell cell in cells[r])
                    {
                        if (cell.VMerge != "restart") continue;
                        int span = 1;
                        for (int r2 = r + 1; r2 < cells.Count; r2++)
                        {
                            TableCell below = cells[r2].FirstOrDefault(c => c.Col == cell.Col);
                            if (below == null || below.VMerge != "continue") break;
                            span++;
                        }
                        cell.RowSpan = span;
                    }

                // 4. Поля ячеек и отступ таблицы
                XElement mar = tblPr?.Element(W + "tblCellMar");
                double mTop = CellMargin(mar, "top", 0);
                double mLeft = CellMargin(mar, "left", 108);   // Word по умолчанию 0.19 см
                double mBottom = CellMargin(mar, "bottom", 0);
                double mRight = CellMargin(mar, "right", 108);
                string padding = $"padding:{Px(mTop)} {Px(mRight)} {Px(mBottom)} {Px(mLeft)};";

                double indent = Num(tblPr?.Element(W + "tblInd")?.Attribute(W + "w"));
                XElement borders = tblPr?.Element(W + "tblBorders");
                double total = columns.Sum();

                var sb = new StringBuilder();
                sb.Append($"<table style=\"border-collapse:collapse;table-layout:fixed;width:{Px(total)};");
                if (indent != 0) sb.Append($"margin-left:{Px(indent)};");
                sb.Append("\">\n");

                sb.Append("<colgroup>");
                foreach (double c in columns) sb.Append($"<col style=\"width:{Px(c)};\"/>");
                sb.Append("</colgroup>\n");

                foreach (List<TableCell> line in cells)
                {
                    sb.Append("<tr>");
                    foreach (TableCell cell in line)
                    {
                        if (cell.VMerge == "continue") continue; // покрыта ячейкой сверху

                        string attrs = "";
                        if (cell.ColSpan > 1) attrs += $" colspan=\"{cell.ColSpan}\"";
                        if (cell.RowSpan > 1) attrs += $" rowspan=\"{cell.RowSpan}\"";

                        string vAlign = Val(cell.Element.Element(W + "tcPr")?.Element(W + "vAlign")) switch
                        {
                            "center" => "middle",
                            "bottom" => "bottom",
                            _ => "top"
                        };

                        string borderCss = CellBorderCss(cell.Element, borders);
                        sb.Append($"<td{attrs} style=\"{borderCss}{padding}vertical-align:{vAlign};\">");
                        foreach (XElement el in cell.Element.Elements())
                            sb.Append(RenderBlock(el));
                        sb.Append("</td>");
                    }
                    sb.Append("</tr>\n");
                }
                sb.Append("</table>\n");
                return sb.ToString();
            }

            private static int GridSpan(XElement tc)
            {
                int n = (int)Num(tc.Element(W + "tcPr")?.Element(W + "gridSpan")?.Attribute(W + "val"));
                return n > 0 ? n : 1;
            }

            private static string VMergeVal(XElement tc)
            {
                XElement vm = tc.Element(W + "tcPr")?.Element(W + "vMerge");
                if (vm == null) return null;
                string v = (string)vm.Attribute(W + "val");
                return string.IsNullOrEmpty(v) ? "continue" : v; // <w:vMerge/> без val = continue
            }

            private static double CellMargin(XElement mar, string side, double fallback)
            {
                XElement el = mar?.Element(W + side);
                if (el == null) return fallback;
                if ((string)el.Attribute(W + "type") == "nil") return 0;
                return Num(el.Attribute(W + "w"));
            }

            private static string CellBorderCss(XElement tc, XElement tblBorders)
            {
                XElement tcBorders = tc.Element(W + "tcPr")?.Element(W + "tcBorders");
                var sb = new StringBuilder();
                foreach (string side in new[] { "top", "left", "bottom", "right" })
                {
                    XElement b = tcBorders?.Element(W + side) ?? tblBorders?.Element(W + side);
                    if (b == null && tblBorders != null)
                        b = tblBorders.Element(W + (side == "top" || side == "bottom" ? "insideH" : "insideV"));
                    sb.Append(BorderCss(side, b));
                }
                return sb.ToString();
            }

            private static string BorderCss(string side, XElement b)
            {
                if (b == null) return "";
                string val = (string)b.Attribute(W + "val");
                if (val == "nil" || val == "none") return $"border-{side}:none;";

                double sz = Num(b.Attribute(W + "sz"));      // 1/8 пункта
                double px = sz > 0 ? sz / 6.0 : 1.0;         // 1/8 pt → px
                string color = (string)b.Attribute(W + "color");
                if (string.IsNullOrEmpty(color) || color == "auto") color = "000000";
                string style = val == "double" ? "double" : (val == "dashed" || val == "dotted" ? val : "solid");

                return $"border-{side}:{px.ToString("0.##", CultureInfo.InvariantCulture)}px {style} #{color};";
            }

            // ---------- Картинки ----------

            private string RenderImage(XElement drawing)
            {
                string relId = (string)drawing.Descendants(A + "blip").FirstOrDefault()?.Attribute(R + "embed");
                if (relId == null || !_rels.TryGetValue(relId, out string target)) return "";

                string entryPath = target.StartsWith("/") ? target.TrimStart('/') : "word/" + target;
                ZipArchiveEntry entry = _zip.GetEntry(entryPath);
                if (entry == null) return "";

                using Stream s = entry.Open();
                using var ms = new MemoryStream();
                s.CopyTo(ms);

                string size = "";
                XElement extent = drawing.Descendants(WP + "extent").FirstOrDefault();
                if (extent != null)
                {
                    double cx = Num(extent.Attribute("cx")) / 9525.0; // EMU → px
                    double cy = Num(extent.Attribute("cy")) / 9525.0;
                    if (cx > 0 && cy > 0)
                        size = $"width:{cx.ToString("0", CultureInfo.InvariantCulture)}px;height:{cy.ToString("0", CultureInfo.InvariantCulture)}px;";
                }

                string mime = Path.GetExtension(entryPath).ToLowerInvariant() switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".gif" => "image/gif",
                    ".bmp" => "image/bmp",
                    _ => "image/png"
                };

                return $"<img src=\"data:{mime};base64,{Convert.ToBase64String(ms.ToArray())}\" style=\"{size}\"/>";
            }

            // ---------- Стили: наследование + прямое форматирование ----------

            private XElement EffectivePPr(XElement p)
            {
                var layers = new List<XElement>();
                XElement def = _docDefaults?.Element(W + "pPrDefault")?.Element(W + "pPr");
                if (def != null) layers.Add(def);

                string styleId = (string)p.Element(W + "pPr")?.Element(W + "pStyle")?.Attribute(W + "val");
                foreach (XElement st in StyleChain(styleId))
                {
                    XElement sp = st.Element(W + "pPr");
                    if (sp != null) layers.Add(sp);
                }

                XElement direct = p.Element(W + "pPr");
                if (direct != null) layers.Add(direct);

                return MergePr(layers);
            }

            private XElement EffectiveRPr(XElement r, XElement pPr)
            {
                var layers = new List<XElement>();
                XElement def = _docDefaults?.Element(W + "rPrDefault")?.Element(W + "rPr");
                if (def != null) layers.Add(def);

                string pStyleId = (string)pPr.Element(W + "pStyle")?.Attribute(W + "val");
                foreach (XElement st in StyleChain(pStyleId))
                {
                    XElement x = st.Element(W + "rPr");
                    if (x != null) layers.Add(x);
                }

                XElement paraMark = pPr.Element(W + "rPr");
                if (paraMark != null) layers.Add(paraMark);

                string rStyleId = (string)r.Element(W + "rPr")?.Element(W + "rStyle")?.Attribute(W + "val");
                foreach (XElement st in StyleChain(rStyleId))
                {
                    XElement x = st.Element(W + "rPr");
                    if (x != null) layers.Add(x);
                }

                XElement direct = r.Element(W + "rPr");
                if (direct != null) layers.Add(direct);

                return MergePr(layers);
            }

            private IEnumerable<XElement> StyleChain(string styleId)
            {
                var chain = new List<XElement>();
                var visited = new HashSet<string>();
                string cur = styleId;
                while (!string.IsNullOrEmpty(cur) && visited.Add(cur) && _styles.TryGetValue(cur, out XElement st))
                {
                    chain.Add(st);
                    cur = (string)st.Element(W + "basedOn")?.Attribute(W + "val");
                }
                chain.Reverse();
                return chain;
            }

            private static XElement MergePr(IEnumerable<XElement> layers)
            {
                var merged = new XElement(W + "pr");
                foreach (XElement layer in layers)
                    foreach (XElement child in layer.Elements())
                    {
                        XElement existing = merged.Element(child.Name);
                        if (existing != null) existing.ReplaceWith(new XElement(child));
                        else merged.Add(new XElement(child));
                    }
                return merged;
            }
        }
    }
}