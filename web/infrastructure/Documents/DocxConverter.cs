using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace web.Infrastructure.Documents;

/// <summary>
/// Laver et Word-dokument om til Markdown: overskrifter, afsnit, fed og kursiv, lister, tabeller, links, billeder og bokse.
/// Farver, skrifttyper, sidehoved, sidefod og sideskift følger ikke med.
/// </summary>
public static partial class DocxConverter
{
    private const long MaxPartBytes = 50L * 1024 * 1024;

    private static readonly XNamespace W = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
    private static readonly XNamespace A = "http://schemas.openxmlformats.org/drawingml/2006/main";
    private static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Wp = "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing";

    private enum BlockKind { Text, Heading, ListItem, Quote, Code, Caption, Line, Table }

    private sealed record Block(BlockKind Kind, string Text, int Level = 0, bool Ordered = false, string List = "", int Number = 0);

    private sealed record Style(string Name, string? BasedOn, XElement? Properties);

    /// <param name="docx">Word-filen. Strømmen skal kunne spoles.</param>
    /// <param name="saveImage">Gemmer et billede (indhold og filendelse) og returnerer den sti, dokumentet skal henvise til. Null, hvis billedtypen ikke kan vises.</param>
    /// <exception cref="InvalidDataException">Filen er ødelagt eller ikke et Word-dokument.</exception>
    public static string Convert(Stream docx, Func<byte[], string, string?> saveImage)
    {
        try
        {
            using var archive = new ZipArchive(docx, ZipArchiveMode.Read, leaveOpen: true);
            return new Reader(archive, saveImage).Read();
        }
        catch (Exception ex) when (ex is XmlException or NotSupportedException or ArgumentOutOfRangeException or FormatException)
        {
            throw new InvalidDataException("Filen er ikke et Word-dokument, eller den er ødelagt.", ex);
        }
    }

    private sealed class Reader(ZipArchive archive, Func<byte[], string, string?> saveImage)
    {
        private readonly Dictionary<string, string> _links = [];
        private readonly Dictionary<string, Style> _styles = [];
        private readonly Dictionary<(string List, int Level), bool> _ordered = [];
        private readonly Dictionary<(string List, int Level), int> _counters = [];
        private readonly Dictionary<string, string?> _images = [];
        private bool _hasTitle;

        public string Read()
        {
            var body = Load("word/document.xml")?.Root?.Element(W + "body") ?? throw new InvalidDataException("word/document.xml mangler.");
            foreach (var link in Load("word/_rels/document.xml.rels")?.Root?.Elements() ?? [])
            {
                _links[(string?)link.Attribute("Id") ?? string.Empty] = (string?)link.Attribute("Target") ?? string.Empty;
            }

            foreach (var style in Load("word/styles.xml")?.Root?.Elements(W + "style") ?? [])
            {
                _styles[(string?)style.Attribute(W + "styleId") ?? string.Empty] =
                    new Style(Value(style, "name") ?? string.Empty, Value(style, "basedOn"), style.Element(W + "pPr"));
            }

            ReadNumbering();
            _hasTitle = body.Descendants(W + "pStyle").Any(x => StyleName((string?)x.Attribute(W + "val")) == "title");
            return Write(ReadBlocks(body));
        }

        private XDocument? Load(string name)
        {
            if (archive.GetEntry(name) is not { } entry)
            {
                return null;
            }

            using var stream = new MemoryStream(ReadPart(entry));
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            return XDocument.Load(reader, LoadOptions.PreserveWhitespace);
        }

        // Der læses aldrig mere end grænsen, også når ZIP-filen oplyser en forkert størrelse.
        private static byte[] ReadPart(ZipArchiveEntry entry)
        {
            using var source = entry.Open();
            using var target = new MemoryStream();
            var buffer = new byte[81920];
            for (int read; (read = source.Read(buffer)) > 0;)
            {
                target.Write(buffer, 0, read);
                if (target.Length > MaxPartBytes)
                {
                    throw new InvalidDataException($"{entry.FullName} er for stor.");
                }
            }

            return target.ToArray();
        }

        private void ReadNumbering()
        {
            var root = Load("word/numbering.xml")?.Root;
            var formats = (root?.Elements(W + "abstractNum") ?? []).ToDictionary(
                x => (string?)x.Attribute(W + "abstractNumId") ?? string.Empty,
                x => x.Elements(W + "lvl").ToDictionary(l => Number((string?)l.Attribute(W + "ilvl")), l => Value(l, "numFmt") is not ("bullet" or "none" or null)));
            foreach (var list in root?.Elements(W + "num") ?? [])
            {
                foreach (var (level, ordered) in formats.GetValueOrDefault(Value(list, "abstractNumId") ?? string.Empty) ?? [])
                {
                    _ordered[((string?)list.Attribute(W + "numId") ?? string.Empty, level)] = ordered;
                }
            }
        }

        private List<Block> ReadBlocks(XElement parent)
        {
            List<Block> blocks = [];
            foreach (var element in parent.Elements())
            {
                if (element.Name == W + "p")
                {
                    ReadParagraph(element, blocks);
                }
                else if (element.Name == W + "tbl")
                {
                    ReadTable(element, blocks);
                }
                else if (element.Name == W + "sdt")
                {
                    blocks.AddRange(ReadBlocks(element.Element(W + "sdtContent") ?? element));
                }
                else if (element.Name == W + "ins" || element.Name == W + "customXml" || element.Name == W + "smartTag")
                {
                    blocks.AddRange(ReadBlocks(element));
                }
            }

            return blocks;
        }

        private void ReadParagraph(XElement paragraph, List<Block> blocks)
        {
            var properties = paragraph.Element(W + "pPr");
            var styleId = Value(properties, "pStyle");
            var name = StyleName(styleId);
            var heading = HeadingLevel(styleId);
            var isCode = name is "prompt" or "codetext" or "code" or "html preformatted" or "plain text";

            List<string> images = [];
            var text = ReadInline(paragraph, plain: isCode, noBold: heading > 0, images).Trim('\n', ' ');
            blocks.AddRange(images.Select(x => new Block(BlockKind.Text, x)));
            if (text.Length == 0)
            {
                return;
            }

            if (AnswerLineRegex().IsMatch(text))
            {
                blocks.Add(new Block(BlockKind.Line, text));
            }
            else if (heading > 0)
            {
                blocks.Add(new Block(BlockKind.Heading, text.Replace("\\\n", " "), heading));
            }
            else if (isCode)
            {
                blocks.Add(new Block(BlockKind.Code, text));
            }
            else if (ListOf(properties, styleId) is { } list)
            {
                AddListItem(list, text, blocks);
            }
            else
            {
                var kind = name is "example" or "note" or "callout" or "callouttext" or "quote" or "intense quote" ? BlockKind.Quote
                    : name == "caption" ? BlockKind.Caption
                    : BlockKind.Text;
                blocks.Add(new Block(kind, text));
            }
        }

        private void AddListItem((string List, int Level) list, string text, List<Block> blocks)
        {
            var ordered = _ordered.GetValueOrDefault(list);
            var number = _counters[list] = _counters.GetValueOrDefault(list) + 1;
            foreach (var deeper in _counters.Keys.Where(x => x.List == list.List && x.Level > list.Level).ToList())
            {
                _counters.Remove(deeper);
            }

            blocks.Add(new Block(BlockKind.ListItem, text, Math.Min(list.Level, 5), ordered, list.List, number));
        }

        // En liste kan stå på afsnittet selv eller på typografien. numId 0 betyder, at listen er slået fra.
        private (string List, int Level)? ListOf(XElement? properties, string? styleId)
        {
            var numbering = properties?.Element(W + "numPr");
            for (var style = Find(styleId); numbering is null && style is not null; style = Find(style.BasedOn))
            {
                numbering = style.Properties?.Element(W + "numPr");
            }

            var id = Value(numbering, "numId");
            if (id is not null)
            {
                return id == "0" ? null : (id, Number(Value(numbering, "ilvl")));
            }

            var name = StyleName(styleId);
            return name.StartsWith("list bullet", StringComparison.Ordinal) || name.StartsWith("list number", StringComparison.Ordinal) ? (name, 0) : null;
        }

        private void ReadTable(XElement table, List<Block> blocks)
        {
            var rows = table.Elements(W + "tr").Select(x => x.Elements(W + "tc").ToList()).Where(x => x.Count > 0).ToList();
            if (rows.Count == 0)
            {
                return;
            }

            // En tabel med én kolonne er en boks, og én med én række er brugt til at stille noget op ved siden af hinanden.
            if (rows.All(x => x.Count == 1))
            {
                foreach (var block in rows.SelectMany(x => ReadBlocks(x[0])))
                {
                    blocks.Add(block.Kind == BlockKind.Text && !block.Text.StartsWith("![", StringComparison.Ordinal) ? block with { Kind = BlockKind.Quote } : block);
                }

                return;
            }

            if (rows.Count == 1)
            {
                blocks.AddRange(rows[0].SelectMany(ReadBlocks));
                return;
            }

            var lines = rows.Select((row, index) => row.SelectMany(cell => ReadCell(cell, isHeader: index == 0)).ToList()).ToList();
            var width = lines.Max(x => x.Count);
            var text = new StringBuilder();
            for (var i = 0; i < lines.Count; i++)
            {
                text.Append("| ").AppendJoin(" | ", lines[i].Concat(Enumerable.Repeat(string.Empty, width - lines[i].Count))).Append(" |\n");
                if (i == 0)
                {
                    text.Append('|').Insert(text.Length, " --- |", width).Append('\n');
                }
            }

            blocks.Add(new Block(BlockKind.Table, text.ToString().TrimEnd('\n')));
        }

        // En celle er én linje i Markdown. Flere afsnit deles med <br>, og en flettet celle følges af tomme.
        private IEnumerable<string> ReadCell(XElement cell, bool isHeader)
        {
            var properties = cell.Element(W + "tcPr");
            var merged = properties?.Element(W + "vMerge") is { } merge && (string?)merge.Attribute(W + "val") != "restart";
            var parts = merged ? [] : ReadBlocks(cell).Select(x => x.Kind switch
            {
                BlockKind.ListItem => (x.Ordered ? $"{x.Number}. " : "• ") + x.Text,
                BlockKind.Code => Escape(x.Text),
                BlockKind.Table => x.Text.Replace('|', ' '),
                BlockKind.Line => Escape(x.Text),
                _ => x.Text
            });
            var text = string.Join("<br>", parts).Replace("\\\n", "<br>").Replace("\n", "<br>").Replace("|", "\\|");
            yield return isHeader ? HeaderBoldRegex().Replace(text, "$1") : text;
            for (var i = Number(Value(properties, "gridSpan")); i > 1; i--)
            {
                yield return string.Empty;
            }
        }

        private string ReadInline(XElement parent, bool plain, bool noBold, List<string> images)
        {
            List<(string Text, bool Bold, bool Italic)> runs = [];
            ReadRuns(parent, runs, plain, noBold, images);

            var result = new StringBuilder();
            for (var i = 0; i < runs.Count;)
            {
                var (_, bold, italic) = runs[i];
                var text = new StringBuilder();
                for (; i < runs.Count && runs[i].Bold == bold && runs[i].Italic == italic; i++)
                {
                    text.Append(runs[i].Text);
                }

                Append(result, text.ToString(), bold, italic);
            }

            return result.ToString();
        }

        // Mærkerne skal stå tæt på ordene, så mellemrum flyttes udenfor. Hver linje har sine egne.
        private static void Append(StringBuilder result, string text, bool bold, bool italic)
        {
            var mark = (bold ? "**" : string.Empty) + (italic ? "*" : string.Empty);
            var first = true;
            foreach (var line in text.Split("\\\n"))
            {
                result.Append(first ? string.Empty : "\\\n");
                first = false;
                var content = line.Trim();
                if (mark.Length == 0 || content.Length == 0 || content.All(x => !char.IsLetterOrDigit(x)))
                {
                    result.Append(line);
                    continue;
                }

                var start = line.Length - line.TrimStart().Length;
                result.Append(line, 0, start).Append(mark).Append(content).Append(new string([.. mark.Reverse()])).Append(line, start + content.Length, line.Length - start - content.Length);
            }
        }

        private void ReadRuns(XElement parent, List<(string Text, bool Bold, bool Italic)> runs, bool plain, bool noBold, List<string> images)
        {
            foreach (var element in parent.Elements())
            {
                if (element.Name == W + "r")
                {
                    var properties = element.Element(W + "rPr");
                    var text = ReadRun(element, plain, images);
                    if (text.Length > 0)
                    {
                        runs.Add((text, !plain && !noBold && IsOn(properties, "b"), !plain && IsOn(properties, "i")));
                    }
                }
                else if (element.Name == W + "hyperlink")
                {
                    List<(string Text, bool Bold, bool Italic)> inner = [];
                    ReadRuns(element, inner, plain, noBold, images);
                    var text = string.Concat(inner.Select(x => x.Text));
                    var target = _links.GetValueOrDefault((string?)element.Attribute(R + "id") ?? string.Empty);
                    runs.Add((plain || target is null || text.Length == 0 ? text : ToLink(text, target), !noBold && inner.Count > 0 && inner.All(x => x.Bold), false));
                }
                else if (element.Name == W + "ins" || element.Name == W + "smartTag" || element.Name == W + "fldSimple" || element.Name == W + "customXml")
                {
                    ReadRuns(element, runs, plain, noBold, images);
                }
                else if (element.Name == W + "sdt" && element.Element(W + "sdtContent") is { } content)
                {
                    ReadRuns(content, runs, plain, noBold, images);
                }
            }
        }

        private static string ToLink(string text, string target)
        {
            var visible = text.Replace("\\", string.Empty).Trim();
            return visible == target || visible == target.TrimEnd('/') ? visible
                : $"[{text.Trim()}]({target.Replace(" ", "%20").Replace("(", "%28").Replace(")", "%29")})";
        }

        private string ReadRun(XElement run, bool plain, List<string> images)
        {
            var text = new StringBuilder();
            foreach (var element in run.Elements())
            {
                switch (element.Name.LocalName)
                {
                    case "t":
                        text.Append(plain ? element.Value : Escape(element.Value));
                        break;
                    case "tab":
                        text.Append(plain ? "    " : " ");
                        break;
                    case "br" when (string?)element.Attribute(W + "type") is null or "textWrapping":
                    case "cr":
                        text.Append(plain ? "\n" : "\\\n");
                        break;
                    case "noBreakHyphen":
                        text.Append('-');
                        break;
                    case "drawing" or "pict" or "object":
                        ReadImages(element, images);
                        break;
                }
            }

            return text.ToString();
        }

        private void ReadImages(XElement drawing, List<string> images)
        {
            var description = drawing.Descendants(Wp + "docPr").Select(x => (string?)x.Attribute("descr")).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x));
            var alt = SpaceRegex().Replace(description ?? string.Empty, " ").Replace("[", string.Empty).Replace("]", string.Empty).Trim();
            foreach (var id in drawing.Descendants(A + "blip").Select(x => (string?)x.Attribute(R + "embed")).OfType<string>())
            {
                if (!_images.TryGetValue(id, out var path))
                {
                    var target = _links.GetValueOrDefault(id) ?? string.Empty;
                    var entry = archive.GetEntry(target.StartsWith('/') ? target[1..] : "word/" + target);
                    _images[id] = path = entry is null ? null : saveImage(ReadPart(entry), Path.GetExtension(target).ToLowerInvariant());
                }

                if (path is not null)
                {
                    images.Add($"![{alt}]({path})");
                }
                else if (alt.Length > 0)
                {
                    images.Add($"*{Escape(alt)}*");
                }
            }
        }

        private int HeadingLevel(string? styleId)
        {
            for (var style = Find(styleId); style is not null; style = Find(style.BasedOn))
            {
                var name = style.Name.ToLowerInvariant();
                if (name == "title")
                {
                    return 1;
                }

                if (HeadingRegex().Match(name) is { Success: true } match)
                {
                    return Math.Min(6, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture) + (_hasTitle ? 1 : 0));
                }
            }

            return 0;
        }

        private Style? Find(string? styleId) => styleId is null ? null : _styles.GetValueOrDefault(styleId);

        private string StyleName(string? styleId) => (Find(styleId)?.Name ?? styleId ?? string.Empty).ToLowerInvariant();

        private static bool IsOn(XElement? properties, string name) =>
            properties?.Element(W + name) is { } element && (string?)element.Attribute(W + "val") is not ("0" or "false" or "none");

        private static string? Value(XElement? parent, string name) => (string?)parent?.Element(W + name)?.Attribute(W + "val");

        private static int Number(string? value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? Math.Min(number, 100) : 0;
    }

    private static string Write(List<Block> blocks)
    {
        var result = new StringBuilder();
        var parenthesis = false;
        for (var i = 0; i < blocks.Count; i++)
        {
            var (block, previous) = (blocks[i], i > 0 ? blocks[i - 1] : null);
            var isSameList = block.Kind == BlockKind.ListItem && previous is { Kind: BlockKind.ListItem } && (previous.List == block.List || previous.Level != block.Level) && previous.Ordered == block.Ordered;
            // To forskellige lister lige efter hinanden får hver sit tegn. Ellers bliver de til én.
            parenthesis = block.Kind == BlockKind.ListItem && previous is { Kind: BlockKind.ListItem } && !isSameList && previous.Ordered == block.Ordered ? !parenthesis
                : isSameList && parenthesis;

            if (previous is not null)
            {
                result.Append(isSameList ? "\n"
                    : block.Kind == BlockKind.Quote && previous.Kind == BlockKind.Quote ? "\n>\n"
                    : block.Kind == BlockKind.Code && previous.Kind == BlockKind.Code ? "\n"
                    : "\n\n");
            }

            switch (block.Kind)
            {
                case BlockKind.Heading:
                    result.Append('#', block.Level).Append(' ').Append(block.Text);
                    break;
                case BlockKind.ListItem:
                    var marker = block.Ordered ? $"{block.Number}{(parenthesis ? ")" : ".")} " : parenthesis ? "* " : "- ";
                    var indent = new string(' ', block.Level * 3);
                    result.Append(indent).Append(marker).Append(block.Text.Replace("\n", "\n" + indent + new string(' ', marker.Length)));
                    break;
                case BlockKind.Quote:
                    result.Append("> ").Append(EscapeStart(block.Text).Replace("\n", "\n> "));
                    break;
                case BlockKind.Code:
                    var isFirst = previous is not { Kind: BlockKind.Code };
                    var isLast = i + 1 == blocks.Count || blocks[i + 1].Kind != BlockKind.Code;
                    result.Append(isFirst ? "```text\n" : string.Empty).Append(block.Text.Replace("```", "'''")).Append(isLast ? "\n```" : string.Empty);
                    break;
                case BlockKind.Caption:
                    result.Append(block.Text.Contains('*') ? block.Text : $"*{block.Text}*");
                    break;
                case BlockKind.Line:
                    // En linje, kursisten skriver på. Den bliver til en vandret streg.
                    result.Append("___");
                    break;
                case BlockKind.Table:
                    result.Append(block.Text);
                    break;
                default:
                    result.Append(EscapeStart(block.Text));
                    break;
            }
        }

        return result.Append('\n').ToString();
    }

    // Kun de tegn, der ellers ville få en betydning i Markdown, så teksten stadig er til at læse og rette.
    private static string Escape(string text) =>
        SpecialRegex().Replace(text.Replace("\r", string.Empty).Replace('\n', ' '), "\\$0");

    // Et tegn, der ellers gør afsnittet til en liste eller overskrift. "1. Åbn filen" er stadig en nummereret liste.
    private static string EscapeStart(string text) => LineStartRegex().Replace(text, "\\$0");

    [GeneratedRegex(@"[*`\\]|<(?=[A-Za-z/!?])|(?<![A-Za-z0-9])_(?=[^\s_])|(?<=[^\s_])_(?![A-Za-z0-9_])|\](?=\()")]
    private static partial Regex SpecialRegex();

    [GeneratedRegex(@"\A(?:[-+](?=\s)|#{1,6}(?=\s)|>|~~~|---)")]
    private static partial Regex LineStartRegex();

    [GeneratedRegex(@"\A(?:[_.…\s\\]*_{3,}[_.…\s\\]*)\z")]
    private static partial Regex AnswerLineRegex();

    [GeneratedRegex(@"\*\*(.+?)\*\*")]
    private static partial Regex HeaderBoldRegex();

    [GeneratedRegex(@"\Aheading ([1-9])\z")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex SpaceRegex();
}
