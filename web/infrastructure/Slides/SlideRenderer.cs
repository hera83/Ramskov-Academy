using System.Globalization;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;

namespace web.Infrastructure.Slides;

/// <summary>
/// Bygger et slides HTML op igen kun af de tilladte elementer, klasser og attributter. Alt andet fjernes sammen med sit indhold.
/// Resultatet indeholder derfor aldrig scripts, styles, links eller adresser fra kurset selv.
/// </summary>
public static class SlideRenderer
{
    private static readonly HashSet<string> AllowedElements =
    [
        "section", "div", "h1", "h2", "h3", "p", "ul", "ol", "li", "blockquote", "pre", "code",
        "table", "thead", "tbody", "tfoot", "tr", "th", "td", "strong", "b", "em", "i", "u", "span", "small",
        "figure", "figcaption", "img", "video", "br", "hr"
    ];

    private static readonly HashSet<string> AllowedClasses =
    [
        "title-slide", "subtitle", "eyebrow", "accent-line", "columns", "wide-left", "three-columns", "panel", "callout",
        "flow", "arrow", "big-number", "muted", "compact", "center", "stack", "highlight",
        "front-title", "left", "right", "ink", "good", "warn", "bad"
    ];

    // Et element yderst på slidet med klassen frame har en fast plads på lærredet på 1280 x 720. js/deck.js sætter den.
    private const string FrameClass = "frame";
    private static readonly Dictionary<string, (double Min, double Max)> FrameNumbers = new()
    {
        ["data-x"] = (-2560, 2560),
        ["data-y"] = (-2560, 2560),
        ["data-w"] = (1, 2560),
        ["data-h"] = (1, 2560),
        ["data-scale"] = (0.1, 4)
    };
    private static readonly string[] PlaceNames = ["data-x", "data-y", "data-w", "data-h"];
    private const double CanvasWidth = 1280;
    private const double CanvasHeight = 720;

    /// <param name="html">Slidets oprindelige HTML.</param>
    /// <param name="assetUrl">Adressen på en fil i kursets assets/, eller null, hvis den ikke findes.</param>
    public static RenderedSlide Render(string html, Func<string, string?> assetUrl) => Rewrite(html, assetUrl);

    /// <summary>Renser et slide fra editoren, så det kan gemmes. Billeder og video henviser stadig til kursets assets/.</summary>
    public static string Clean(string html) => Rewrite(html, null).Html;

    // Uden assetUrl bliver medier skrevet, som de står i kursusmappen.
    private static RenderedSlide Rewrite(string html, Func<string, string?>? assetUrl)
    {
        var parser = new HtmlParser();
        var document = parser.ParseDocument(string.Empty);
        // template som omgivelse, så fx en løs tabelrække læses som i browseren.
        var nodes = parser.ParseFragment(html, document.CreateElement("template"));

        var result = new RenderedSlide();
        var output = new StringBuilder(html.Length + 200);
        var text = new StringBuilder(html.Length);
        foreach (var node in nodes)
        {
            Write(node, output, text, result, assetUrl, isTop: true);
        }

        CheckFrames(nodes, result);
        result.Html = output.ToString();
        result.Text = text.ToString();
        result.Removed = [.. result.Removed.Distinct()];
        return result;
    }

    private static bool IsFrame(INode node) => node is IElement element && element.LocalName is not ("img" or "video") && element.ClassList.Contains(FrameClass);

    private static void CheckFrames(IEnumerable<INode> nodes, RenderedSlide result)
    {
        var frames = nodes.Where(IsFrame).Cast<IElement>().ToList();
        result.HasContentBesideFrames = frames.Count > 0 && nodes.Any(x => !IsFrame(x) && (x is IElement || (x is IText && !string.IsNullOrWhiteSpace(x.TextContent))));
        foreach (var frame in frames)
        {
            double[] place = [.. PlaceNames.Select(x => TryReadNumber(frame.GetAttribute(x), FrameNumbers[x], out var number) ? number : double.NaN)];
            result.HasFrameWithoutPlace |= place.Any(double.IsNaN);
            // Én pixel er afrunding. En sammenligning med NaN er altid falsk.
            result.HasFrameOutside |= place[0] < -1 || place[1] < -1 || place[0] + place[2] > CanvasWidth + 1 || place[1] + place[3] > CanvasHeight + 1;
        }
    }

    private static void Write(INode node, StringBuilder output, StringBuilder text, RenderedSlide result, Func<string, string?>? assetUrl, bool isTop = false)
    {
        if (node is IText textNode)
        {
            output.Append(Encode(textNode.Data));
            text.Append(textNode.Data);
            return;
        }

        if (node is not IElement element)
        {
            return;
        }

        var name = element.LocalName;
        if (!AllowedElements.Contains(name))
        {
            result.Removed.Add($"elementet <{name}>");
            return;
        }

        if (name is "img" or "video")
        {
            WriteMedia(element, name == "video", output, result, assetUrl);
            return;
        }

        var isFrame = isTop && element.ClassList.Contains(FrameClass);
        output.Append('<').Append(name);
        foreach (var attribute in element.Attributes)
        {
            WriteAttribute(attribute, name, isTop, isFrame, output, result);
        }

        output.Append('>');
        if (name is "br" or "hr")
        {
            return;
        }

        // Browseren springer det første linjeskift i <pre> over. Er der ét i indholdet, skal det skrives to gange.
        if (name == "pre" && element.TextContent.StartsWith('\n'))
        {
            output.Append('\n');
        }

        foreach (var child in element.ChildNodes)
        {
            Write(child, output, text, result, assetUrl);
        }

        output.Append("</").Append(name).Append('>');
        text.Append(' ');
    }

    private static void WriteAttribute(IAttr attribute, string element, bool isTop, bool isFrame, StringBuilder output, RenderedSlide result)
    {
        bool IsAllowed(string name) => AllowedClasses.Contains(name) || (isTop && name == FrameClass);

        switch (attribute.Name)
        {
            case "class":
                var classes = attribute.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                result.Removed.AddRange(classes.Where(x => !IsAllowed(x)).Select(x => $"klassen {x}"));
                var allowed = string.Join(' ', classes.Where(IsAllowed));
                if (allowed.Length > 0)
                {
                    output.Append(" class=\"").Append(allowed).Append('"');
                }

                break;
            case "colspan" or "rowspan" when element is "td" or "th":
                if (int.TryParse(attribute.Value, NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out var span) && span is >= 1 and <= 12)
                {
                    if (span > 1)
                    {
                        output.Append(' ').Append(attribute.Name).Append("=\"").Append(span).Append('"');
                    }
                }
                else
                {
                    result.Removed.Add($"attributten {attribute.Name}=\"{attribute.Value}\"");
                }

                break;
            case "data-size":
                WriteNumber(attribute, (6, 400), output, result);
                break;
            case "data-valign" when isFrame && attribute.Value is "middle" or "bottom":
                output.Append(" data-valign=\"").Append(attribute.Value).Append('"');
                break;
            default:
                if (isFrame && FrameNumbers.TryGetValue(attribute.Name, out var range))
                {
                    WriteNumber(attribute, range, output, result);
                    break;
                }

                result.Removed.Add($"attributten {attribute.Name}");
                break;
        }
    }

    private static void WriteNumber(IAttr attribute, (double Min, double Max) range, StringBuilder output, RenderedSlide result)
    {
        if (TryReadNumber(attribute.Value, range, out var number))
        {
            output.Append(' ').Append(attribute.Name).Append("=\"").Append(number.ToString("0.####", CultureInfo.InvariantCulture)).Append('"');
        }
        else
        {
            result.Removed.Add($"attributten {attribute.Name}=\"{attribute.Value}\"");
        }
    }

    private static bool TryReadNumber(string? value, (double Min, double Max) range, out double number) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number) && number >= range.Min && number <= range.Max;

    private static void WriteMedia(IElement element, bool isVideo, StringBuilder output, RenderedSlide result, Func<string, string?>? assetUrl)
    {
        result.Removed.AddRange(element.Attributes.Where(x => x.Name is not ("data-asset" or "alt")).Select(x => $"attributten {x.Name}"));

        var path = element.GetAttribute("data-asset") ?? string.Empty;
        var alt = Encode(element.GetAttribute("alt") ?? string.Empty);
        if (path.Length > 0)
        {
            result.Assets.Add(path);
        }

        var isValid = CourseFormat.IsValidPath(path) && path.StartsWith(CourseFormat.AssetFolder, StringComparison.Ordinal) &&
            (isVideo ? CourseFormat.IsVideo(path) : CourseFormat.IsImage(path));
        if (assetUrl is null)
        {
            if (isValid)
            {
                output.Append(isVideo ? "<video" : "<img").Append(" data-asset=\"").Append(path).Append('"');
                output.Append(isVideo ? "></video>" : $" alt=\"{alt}\">");
            }

            return;
        }

        // Editoren skal kunne gemme stien igen.
        var url = isValid ? assetUrl(path) : null;
        var asset = isValid ? $" data-asset=\"{path}\"" : string.Empty;
        if (url is null)
        {
            result.MissingAssets.Add(path);
            output.Append("<div class=\"asset-missing\"").Append(asset).Append('>').Append(isVideo ? "Video" : alt.Length > 0 ? alt : "Billede mangler").Append("</div>");
        }
        else if (isVideo)
        {
            output.Append("<video").Append(asset).Append(" src=\"").Append(Encode(url)).Append("\" controls preload=\"metadata\"></video>");
        }
        else
        {
            output.Append("<img").Append(asset).Append(" src=\"").Append(Encode(url)).Append("\" alt=\"").Append(alt).Append("\" draggable=\"false\">");
        }
    }

    // Kun de tegn, der har betydning i HTML. WebUtility.HtmlEncode skriver også æ, ø og å som talkoder.
    private static string Encode(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");
}
