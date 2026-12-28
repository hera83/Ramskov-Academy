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
        "table", "thead", "tbody", "tfoot", "tr", "th", "td", "strong", "b", "em", "i", "span", "small",
        "figure", "figcaption", "img", "video", "br", "hr"
    ];

    private static readonly HashSet<string> AllowedClasses =
    [
        "title-slide", "subtitle", "eyebrow", "accent-line", "columns", "wide-left", "three-columns", "panel", "callout",
        "flow", "arrow", "big-number", "muted", "compact", "center", "stack", "highlight"
    ];

    /// <param name="html">Slidets oprindelige HTML.</param>
    /// <param name="assetUrl">Adressen på en fil i kursets assets/, eller null, hvis den ikke findes.</param>
    public static RenderedSlide Render(string html, Func<string, string?> assetUrl)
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
            Write(node, output, text, result, assetUrl);
        }

        result.Html = output.ToString();
        result.Text = text.ToString();
        result.Removed = [.. result.Removed.Distinct()];
        return result;
    }

    private static void Write(INode node, StringBuilder output, StringBuilder text, RenderedSlide result, Func<string, string?> assetUrl)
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

        output.Append('<').Append(name);
        foreach (var attribute in element.Attributes)
        {
            WriteAttribute(attribute, name, output, result);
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

    private static void WriteAttribute(IAttr attribute, string element, StringBuilder output, RenderedSlide result)
    {
        switch (attribute.Name)
        {
            case "class":
                var classes = attribute.Value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                result.Removed.AddRange(classes.Where(x => !AllowedClasses.Contains(x)).Select(x => $"klassen {x}"));
                var allowed = string.Join(' ', classes.Where(AllowedClasses.Contains));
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
            default:
                result.Removed.Add($"attributten {attribute.Name}");
                break;
        }
    }

    private static void WriteMedia(IElement element, bool isVideo, StringBuilder output, RenderedSlide result, Func<string, string?> assetUrl)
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
        var url = isValid ? assetUrl(path) : null;
        if (url is null)
        {
            result.MissingAssets.Add(path);
            output.Append("<div class=\"asset-missing\">").Append(isVideo ? "Video" : alt.Length > 0 ? alt : "Billede mangler").Append("</div>");
        }
        else if (isVideo)
        {
            output.Append("<video src=\"").Append(Encode(url)).Append("\" controls preload=\"metadata\"></video>");
        }
        else
        {
            output.Append("<img src=\"").Append(Encode(url)).Append("\" alt=\"").Append(alt).Append("\" draggable=\"false\">");
        }
    }

    // Kun de tegn, der har betydning i HTML. WebUtility.HtmlEncode skriver også æ, ø og å som talkoder.
    private static string Encode(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");
}
