using System.Text.RegularExpressions;

namespace web.Infrastructure.Documents;

/// <summary>Læser et Markdown-dokument uden at vise det.</summary>
public static partial class MarkdownDocument
{
    /// <summary>Stierne i kurset på de billeder, dokumentet bruger, fx assets/dokumenter/guide/billede-01.jpg.</summary>
    public static HashSet<string> Assets(string markdown) =>
        [.. AssetRegex().Matches(markdown).Select(x => x.Groups[1].Value)];

    // ![Tekst](../assets/sti.jpg "Titel")
    [GeneratedRegex(@"!\[[^\]]*\]\(<?(?:\.{0,2}/)*(assets/[A-Za-z0-9._/-]+)")]
    private static partial Regex AssetRegex();
}
