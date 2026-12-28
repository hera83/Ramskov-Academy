using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace web.Infrastructure.Documents;

/// <summary>
/// Viser et Markdown-dokument som HTML. HTML i dokumentet bliver til tekst, og links og billeder går kun til kursets egne filer,
/// http(s) og mailto, så resultatet er sikkert at sætte ind på siden.
/// </summary>
public static partial class MarkdownRenderer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables()
        .UseAutoLinks()
        .UseTaskLists()
        .UseEmphasisExtras()
        .Build();

    /// <param name="markdown">Dokumentet.</param>
    /// <param name="resolve">Finder adressen på en fil i kurset ud fra stien fra kursets rod, eller null, hvis den ikke findes.</param>
    public static string ToHtml(string markdown, Func<string, MarkdownLink?> resolve)
    {
        var document = Markdown.Parse(markdown, Pipeline);
        foreach (var link in document.Descendants<LinkInline>().ToList())
        {
            Resolve(link, resolve);
        }

        foreach (var link in document.Descendants<AutolinkInline>().ToList())
        {
            if (link.IsEmail || IsWebAddress(link.Url)) OpenInNewTab(link);
            else link.ReplaceBy(new LiteralInline(link.Url));
        }

        // Justering af kolonner bliver til style-attributter, som siden ikke tillader.
        foreach (var column in document.Descendants<Table>().SelectMany(x => x.ColumnDefinitions))
        {
            column.Alignment = null;
        }

        // Linjeskift i en tabelcelle kan i Markdown kun skrives som <br>. Det er det eneste stykke HTML, der er tilladt.
        return CellRegex().Replace(document.ToHtml(Pipeline), cell => cell.Value.Replace("&lt;br&gt;", "<br>").Replace("&lt;br/&gt;", "<br>"));
    }

    private static void Resolve(LinkInline link, Func<string, MarkdownLink?> resolve)
    {
        var url = link.Url ?? string.Empty;
        if (!link.IsImage && (IsWebAddress(url) || url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)))
        {
            OpenInNewTab(link);
            return;
        }

        if (resolve(ToCoursePath(url)) is { } target)
        {
            link.Url = target.Url;
            if (target.DocumentId is { } id)
            {
                link.GetAttributes().AddProperty("data-document", id.ToString());
            }

            return;
        }

        // Peger på noget, der ikke findes, eller på en adresse, der ikke er tilladt: kun teksten bliver tilbage.
        var text = new ContainerInline();
        while (link.FirstChild is { } child)
        {
            child.Remove();
            text.AppendChild(child);
        }

        link.ReplaceBy(text);
    }

    /// <summary>Stien fra kursets rod. "../" og "./" foran springes over, så et link stadig virker, når dokumentet flyttes.</summary>
    private static string ToCoursePath(string url)
    {
        var end = url.IndexOfAny(['?', '#']);
        return LeadingRegex().Replace(Uri.UnescapeDataString(end < 0 ? url : url[..end]), string.Empty);
    }

    private static bool IsWebAddress(string url) =>
        url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase);

    private static void OpenInNewTab(IMarkdownObject link)
    {
        var attributes = link.GetAttributes();
        attributes.AddPropertyIfNotExist("target", "_blank");
        attributes.AddPropertyIfNotExist("rel", "noopener noreferrer");
    }

    [GeneratedRegex(@"<t([dh])>.*?</t\1>", RegexOptions.Singleline)]
    private static partial Regex CellRegex();

    [GeneratedRegex(@"\A(?:\.{0,2}/)+")]
    private static partial Regex LeadingRegex();
}
