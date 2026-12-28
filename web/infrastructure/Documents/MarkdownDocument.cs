using System.Text.RegularExpressions;
using web.Infrastructure.Slides;

namespace web.Infrastructure.Documents;

/// <summary>Læser og retter henvisninger i et Markdown-dokument uden at vise det.</summary>
public static partial class MarkdownDocument
{
    /// <summary>Stierne i kurset på de billeder, dokumentet bruger, fx assets/dokumenter/guide/billede-01.jpg.</summary>
    public static HashSet<string> Assets(string markdown) =>
        [.. AssetRegex().Matches(markdown).Select(x => x.Groups[1].Value)];

    /// <summary>
    /// Den fil i kurset, et link i et dokument peger på, eller null. Linket læses ud fra dokumentets egen mappe og ellers fra kursets rod,
    /// så et link også virker, når det er skrevet som kursister/kursistmateriale.md.
    /// </summary>
    public static string? Resolve(string documentPath, string url, Func<string, bool> exists)
    {
        var end = url.IndexOfAny(['?', '#']);
        var path = Uri.UnescapeDataString(end < 0 ? url : url[..end]);
        if (path.Length == 0 || path.Contains(':'))
        {
            return null;
        }

        var parts = path.StartsWith('/') ? [] : CourseFormat.ParentOf(documentPath).Split('/').ToList();
        foreach (var part in path.Split('/').Where(x => x is not ("" or ".")))
        {
            if (part != "..") parts.Add(part);
            else if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
        }

        var relative = string.Join('/', parts);
        var fromRoot = LeadingRegex().Replace(path, string.Empty);
        return exists(relative) ? relative : exists(fromRoot) ? fromRoot : null;
    }

    /// <summary>Retter links og billeder, når dokumentet eller det, de peger på, har fået en ny sti.</summary>
    /// <param name="markdown">Dokumentet.</param>
    /// <param name="oldPath">Dokumentets sti før.</param>
    /// <param name="exists">Om en sti fandtes i kurset før.</param>
    /// <param name="newPath">Den nye sti for en fil, eller den samme, hvis den ikke er flyttet.</param>
    public static string MoveLinks(string markdown, string oldPath, Func<string, bool> exists, Func<string, string> newPath)
    {
        var folder = CourseFormat.ParentOf(newPath(oldPath));
        return LinkRegex().Replace(markdown, match =>
        {
            var url = match.Groups["url"].Value;
            if (Resolve(oldPath, url, exists) is not { } target || (newPath(target) == target && folder == CourseFormat.ParentOf(oldPath)))
            {
                return match.Value;
            }

            var relative = Path.GetRelativePath("/" + folder, "/" + newPath(target)).Replace('\\', '/');
            return match.Groups["before"].Value + relative;
        });
    }

    // ![Tekst](../assets/sti.jpg "Titel")
    [GeneratedRegex(@"!\[[^\]]*\]\(<?(?:\.{0,2}/)*(assets/[A-Za-z0-9._/-]+)")]
    private static partial Regex AssetRegex();

    [GeneratedRegex(@"(?<before>\]\(<?)(?<url>[^)\s>#?]+)")]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"\A(?:\.{0,2}/)+")]
    private static partial Regex LeadingRegex();
}
