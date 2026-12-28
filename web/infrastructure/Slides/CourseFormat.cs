using System.Text.RegularExpressions;
using Microsoft.AspNetCore.StaticFiles;
using web.Data.Models;

namespace web.Infrastructure.Slides;

/// <summary>Reglerne for kursusformatet: ID, stier, filtyper og længder (documents/undervisnings-instructions.md).</summary>
public static partial class CourseFormat
{
    public const int MaxSlugLength = 100;
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 2000;
    public const int MaxCategoryLength = 100;
    public const int MaxPathLength = 200;
    public const int MaxHtmlLength = 100_000;
    public const int MaxNotesLength = 20_000;

    public const string AssetFolder = "assets/";
    public const string MaterialFolder = "materialer/";
    public const string ExerciseFolder = "oevelser/";
    public const string SlideFolder = "slides/";
    public const string StudentMaterial = "materialer/kursistmateriale.docx";
    public const string InstructorGuide = "materialer/instruktoerguide.docx";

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

    /// <summary>En relativ sti uden mellemrum, æ, ø, å og andre specialtegn. I øvelsesmapper må navne også starte med punktum og understregning.</summary>
    public static bool IsValidPath(string? path)
    {
        if (string.IsNullOrEmpty(path) || path.Length > MaxPathLength)
        {
            return false;
        }

        var inExerciseFolder = path.StartsWith(ExerciseFolder, StringComparison.Ordinal) && path.Count(x => x == '/') > 1;
        return path.Split('/').All(x => (inExerciseFolder ? ExerciseNameRegex() : NameRegex()).IsMatch(x) && x is not ("." or ".."));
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
        : path.StartsWith(MaterialFolder, StringComparison.Ordinal) ? CourseFileKind.Material
        : !path.StartsWith(ExerciseFolder, StringComparison.Ordinal) ? null
        : path.IndexOf('/', ExerciseFolder.Length) < 0 ? CourseFileKind.Exercise : CourseFileKind.ExerciseFile;

    /// <summary>Mappen med arbejdsfiler, fx oevelser/arbejdsfiler, for en sti i oevelser/&lt;mappe&gt;/.</summary>
    public static string? ExerciseFolderOf(string path) =>
        KindOf(path) == CourseFileKind.ExerciseFile ? path[..path.IndexOf('/', ExerciseFolder.Length)] : null;

    /// <summary>Dokumenter, der kan slettes ét for ét. Formatet kræver de to faste, og filer i en øvelsesmappe hører sammen.</summary>
    public static bool CanDelete(string path) =>
        KindOf(path) is CourseFileKind.Material or CourseFileKind.Exercise && path is not (StudentMaterial or InstructorGuide);

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z")]
    private static partial Regex SlugRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9._-]*\z")]
    private static partial Regex NameRegex();

    [GeneratedRegex(@"\A[A-Za-z0-9._][A-Za-z0-9._-]*\z")]
    private static partial Regex ExerciseNameRegex();
}
