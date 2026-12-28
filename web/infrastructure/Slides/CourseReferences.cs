using System.Text.RegularExpressions;
using web.Data.Models;

namespace web.Infrastructure.Slides;

/// <summary>Finder henvisninger til kursets egne filer i en tekst, fx oevelser/01-moedet.docx eller bare 01-moedet.docx.</summary>
public partial class CourseReferences
{
    private readonly HashSet<string> _files;
    private readonly HashSet<string> _folders;
    private readonly Dictionary<string, string> _uniqueNames;

    public CourseReferences(IEnumerable<string> coursePaths)
    {
        _files = [.. coursePaths.Where(x => CourseFormat.KindOf(x) is not null)];
        _folders = [.. _files.Select(CourseFormat.ExerciseFolderOf).OfType<string>()];
        // Et bart filnavn er kun en henvisning, når det peger på præcis ét dokument.
        _uniqueNames = _files.Where(x => CourseFormat.KindOf(x) != CourseFileKind.Asset)
            .GroupBy(x => x[(x.LastIndexOf('/') + 1)..])
            .Where(x => x.Count() == 1 && x.Key.IndexOf('.') > 0)
            .ToDictionary(x => x.Key, x => x.Single());
    }

    /// <summary>Alle henvisninger i en tekst uden webadresser, også dem, der peger på noget, der ikke findes.</summary>
    public IEnumerable<CourseReference> Find(string text)
    {
        foreach (Match match in TokenRegex().Matches(text))
        {
            var token = match.Value.TrimEnd('.', '-');
            var path = token.TrimEnd('/');
            if (_files.Contains(path))
            {
                yield return new CourseReference { Index = match.Index, Text = token, FilePath = path };
            }
            else if (_folders.Contains(path))
            {
                yield return new CourseReference { Index = match.Index, Text = token, FolderPath = path };
            }
            else if (_uniqueNames.TryGetValue(path, out var file))
            {
                yield return new CourseReference { Index = match.Index, Text = token, FilePath = file };
            }
            else if (LooksLikeReference(path))
            {
                yield return new CourseReference { Index = match.Index, Text = token };
            }
        }
    }

    private static bool LooksLikeReference(string path) =>
        CourseFormat.KindOf(path) is not null || (!path.Contains('/') && path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase) && path.Length > 5);

    [GeneratedRegex(@"(?<![\w./\\-])[A-Za-z0-9_.][A-Za-z0-9_./-]*")]
    private static partial Regex TokenRegex();
}
