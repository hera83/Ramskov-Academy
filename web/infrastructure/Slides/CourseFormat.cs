using System.Text.RegularExpressions;
using Microsoft.AspNetCore.StaticFiles;

namespace web.Infrastructure.Slides;

/// <summary>Reglerne for kursusformatet: ID, stier, filtyper og længder (documents/undervisnings-instructions.md).</summary>
public static partial class CourseFormat
{
    /// <summary>schemaVersion i course.json. Et ældre kursus bliver opgraderet, når det uploades, eller når appen starter.</summary>
    public const int CurrentVersion = 2;

    public const int MaxSlugLength = 100;
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 2000;
    public const int MaxCategoryLength = 100;
    public const int MaxPathLength = 250;
    public const int MaxHtmlLength = 100_000;
    public const int MaxNotesLength = 20_000;
    public const double MaxSlideMinutes = 999;

    /// <summary>Højst på kursussiden. En ZIP må godt have mere.</summary>
    public const int MaxDurationMinutes = 9999;

    public const string AssetFolder = "assets/";
    public const string DocumentAssetFolder = "assets/dokumenter/";
    public const string StudentFolder = "kursister/";
    public const string ExerciseFolder = "kursister/oevelser/";
    public const string InstructorFolder = "underviser/";
    public const string SlideFolder = "slides/";
    public const string StudentMaterial = "kursister/kursistmateriale.md";
    public const string InstructorGuide = "underviser/instruktoerguide.md";

    // Format 1
    private const string OldMaterialFolder = "materialer/";
    private const string OldExerciseFolder = "oevelser/";

    private static readonly FileExtensionContentTypeProvider ContentTypes = new();

    // Kun disse typer må vises i browseren. Alt andet sendes som download.
    private static readonly Dictionary<string, string> MediaTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif",
        [".mp4"] = "video/mp4",
        [".webm"] = "video/webm"
    };

    public static bool IsValidSlug(string? slug) => slug is not null && slug.Length <= MaxSlugLength && SlugRegex().IsMatch(slug);

    /// <summary>En relativ sti uden mellemrum, æ, ø, å og andre specialtegn. I undermapper til dokumenterne må navne også starte med punktum og understregning.</summary>
    public static bool IsValidPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > MaxPathLength)
        {
            return false;
        }

        // Arbejdsfiler kan fx være .gitignore og __init__.py.
        var inSubfolder = path.Count(x => x == '/') > 1 && !path.StartsWith(AssetFolder, StringComparison.Ordinal) && IsContent(path);
        return path.Split('/').All(x => (inSubfolder ? WorkFileNameRegex() : NameRegex()).IsMatch(x) && x is not ("." or ".."));
    }

    public static bool IsImage(string path) => ContentType(path).StartsWith("image/", StringComparison.Ordinal) && IsMedia(path);

    public static bool IsVideo(string path) => ContentType(path).StartsWith("video/", StringComparison.Ordinal) && IsMedia(path);

    /// <summary>Billeder og video, som kan vises på et slide.</summary>
    public static bool IsMedia(string path) => MediaTypes.ContainsKey(Path.GetExtension(path));

    public static string ContentType(string path) =>
        MediaTypes.TryGetValue(Path.GetExtension(path), out var media) ? media
        : ContentTypes.TryGetContentType(path, out var type) ? type
        : "application/octet-stream";

    /// <summary>Hvilken slags fil stien er, eller null, hvis den ikke hører til i en af formatets mapper.</summary>
    public static CourseFileKind? KindOf(string path) =>
        path.StartsWith(AssetFolder, StringComparison.Ordinal) ? CourseFileKind.Asset
        : path.StartsWith(StudentFolder, StringComparison.Ordinal) ? CourseFileKind.Student
        : path.StartsWith(InstructorFolder, StringComparison.Ordinal) ? CourseFileKind.Instructor
        : null;

    /// <summary>Om stien hører til i en af mapperne i formatets nuværende eller tidligere udgave.</summary>
    public static bool IsContent(string path, int? version = null) =>
        path.StartsWith(AssetFolder, StringComparison.Ordinal) ||
        (version is null or >= CurrentVersion && KindOf(path) is not null) ||
        (version is null or < CurrentVersion && (path.StartsWith(OldMaterialFolder, StringComparison.Ordinal) || path.StartsWith(OldExerciseFolder, StringComparison.Ordinal)));

    /// <summary>Et dokument til kursisterne eller underviseren.</summary>
    public static bool IsDocument(string path) => KindOf(path) is CourseFileKind.Student or CourseFileKind.Instructor;

    public static bool IsMarkdown(string path) => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase);

    public static bool IsWord(string path) => path.EndsWith(".docx", StringComparison.OrdinalIgnoreCase);

    /// <summary>En fil i en mappe under øvelserne. Kursisterne arbejder i den, så den skal beholde sit format.</summary>
    public static bool IsWorkFile(string path) =>
        path.StartsWith(ExerciseFolder, StringComparison.Ordinal) && path.IndexOf('/', ExerciseFolder.Length) > 0;

    /// <summary>Et øvelsesark, der ligger direkte i kursister/oevelser/.</summary>
    public static bool IsExerciseSheet(string path) =>
        path.StartsWith(ExerciseFolder, StringComparison.Ordinal) && path.IndexOf('/', ExerciseFolder.Length) < 0;

    /// <summary>Hvor en sti fra format 1 hører til nu. Instruktørguiden og ekstra materialer har altid været til underviseren.</summary>
    public static string ToCurrentPath(string path) =>
        path.StartsWith(OldExerciseFolder, StringComparison.Ordinal) ? StudentFolder + path
        : path == "materialer/kursistmateriale.docx" ? StudentFolder + "kursistmateriale.docx"
        : path.StartsWith(OldMaterialFolder, StringComparison.Ordinal) ? InstructorFolder + path[OldMaterialFolder.Length..]
        : path;

    /// <summary>Filens navn uden mapper.</summary>
    public static string NameOf(string path) => path[(path.LastIndexOf('/') + 1)..];

    /// <summary>Mapperne, en fil ligger i, uden den yderste: kursister/oevelser/filer/a.csv giver kursister/oevelser og kursister/oevelser/filer.</summary>
    public static IEnumerable<string> FoldersOf(string path)
    {
        for (var i = path.IndexOf('/', path.IndexOf('/') + 1); i > 0; i = path.IndexOf('/', i + 1))
        {
            yield return path[..i];
        }
    }

    /// <summary>Alle mapper til dokumenter: dem, der har filer, og de tomme. Mapperne over dem er med, men ikke kursister og underviser selv.</summary>
    public static SortedSet<string> FoldersIn(IEnumerable<string> paths, IEnumerable<string> emptyFolders) =>
        new(paths.Where(IsDocument).Concat(emptyFolders.Select(x => x + "/x")).SelectMany(FoldersOf), StringComparer.Ordinal);

    /// <summary>Mappen, en fil eller mappe ligger i.</summary>
    public static string ParentOf(string path) => path[..Math.Max(0, path.LastIndexOf('/'))];

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")]
    private static partial Regex SlugRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._-]*\z")]
    private static partial Regex NameRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9._][A-Za-z0-9._-]*\z")]
    private static partial Regex WorkFileNameRegex();
}
