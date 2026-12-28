using System.Text;
using System.Text.RegularExpressions;

namespace web.Infrastructure.Slides;

/// <summary>Finder henvisninger til kursets egne filer i en tekst, fx kursister/oevelser/01-moedet.md eller bare 01-moedet.md.</summary>
public partial class CourseReferences
{
    private readonly HashSet<string> _files;
    private readonly HashSet<string> _folders;
    private readonly Dictionary<string, string> _uniqueNames;

    public CourseReferences(IEnumerable<string> coursePaths)
    {
        _files = [.. coursePaths.Where(x => CourseFormat.IsContent(x))];
        var documents = _files.Where(x => !x.StartsWith(CourseFormat.AssetFolder, StringComparison.Ordinal)).ToList();
        _folders = [.. documents.SelectMany(CourseFormat.FoldersOf)];
        // Et bart filnavn er kun en henvisning, når det peger på præcis ét dokument.
        _uniqueNames = documents.GroupBy(CourseFormat.NameOf)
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

    /// <summary>Skriver henvisninger om, når filer har fået en ny sti. Webadresser og alt andet er uændret.</summary>
    /// <param name="text">Teksten. Det må gerne være HTML eller Markdown.</param>
    /// <param name="newPath">Den nye sti for en fil eller mappe, eller den samme, hvis den ikke er flyttet.</param>
    public string Replace(string text, Func<string, string> newPath)
    {
        var result = new StringBuilder(text.Length);
        foreach (var part in SlideNotes.Split(text, this))
        {
            var old = part.FilePath ?? part.FolderPath;
            var path = old is null ? null : newPath(old);
            result.Append(path is null || path == old ? part.Text
                : part.Text.TrimEnd('/') == old ? path + part.Text[old.Length..]
                : CourseFormat.NameOf(path));
        }

        return result.ToString();
    }

    private static bool LooksLikeReference(string path) =>
        CourseFormat.IsContent(path) || (!path.Contains('/') && MissingNameRegex().IsMatch(path));

    // Navne som README.md og CLAUDE.md nævnes ofte uden at være en fil i kurset. Word-filer og øvelsesark er altid ment som en.
    [GeneratedRegex(@"\A(?:.+\.docx|[0-9]{2}-.+\.md)\z", RegexOptions.IgnoreCase)]
    private static partial Regex MissingNameRegex();

    [GeneratedRegex(@"(?<![\w./\\-])[A-Za-z0-9_.][A-Za-z0-9_./-]*")]
    private static partial Regex TokenRegex();
}
