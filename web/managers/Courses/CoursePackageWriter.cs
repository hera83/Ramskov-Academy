using System.IO.Compression;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

/// <summary>Pakker et kursus som ZIP i samme format, som det uploades i. Et kursus, der ikke er opgraderet endnu, pakkes i sit eget format.</summary>
public static class CoursePackageWriter
{
    // Danske tegn skrives som de er, så course.json er til at læse og rette.
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static async Task WriteAsync(ZipArchive archive, SaveCourseDto course, CancellationToken cancellationToken)
    {
        await WriteTextAsync(archive, $"{course.Slug}/course.json", Manifest(course), cancellationToken);
        foreach (var slide in course.Slides)
        {
            await WriteTextAsync(archive, $"{course.Slug}/{slide.FilePath}", slide.Html, cancellationToken);
        }

        foreach (var file in course.Files)
        {
            await using var source = file.OpenRead();
            await WriteEntryAsync(archive, $"{course.Slug}/{file.CoursePath}", source, cancellationToken);
        }
    }

    private static string Manifest(SaveCourseDto course) => new JsonObject
    {
        ["schemaVersion"] = Math.Max(1, course.FormatVersion),
        ["id"] = course.Slug,
        ["title"] = course.Title,
        ["description"] = course.Description,
        ["category"] = course.Category,
        ["durationMinutes"] = course.DurationMinutes,
        ["cover"] = course.CoverPath,
        ["slides"] = new JsonArray([.. course.Slides.Select(x => Slide(x, course.FormatVersion))])
    }.ToJsonString(JsonOptions) + "\n";

    private static JsonObject Slide(CourseSlideDto slide, int formatVersion)
    {
        var result = new JsonObject { ["file"] = slide.FilePath, ["title"] = slide.Title };
        if (formatVersion >= CourseFormat.CurrentVersion)
        {
            result["minutes"] = slide.Minutes;
        }

        result["notes"] = slide.Notes;
        return result;
    }

    private static async Task WriteTextAsync(ZipArchive archive, string path, string text, CancellationToken cancellationToken)
    {
        using var source = new MemoryStream(Encoding.UTF8.GetBytes(text));
        await WriteEntryAsync(archive, path, source, cancellationToken);
    }

    public static async Task WriteEntryAsync(ZipArchive archive, string path, Stream source, CancellationToken cancellationToken)
    {
        // Billeder, video og Office-filer er allerede pakket. At pakke dem igen tager tid uden at spare plads.
        var level = CourseFormat.IsMedia(path) || Path.GetExtension(path).ToLowerInvariant() is ".docx" or ".xlsx" or ".pptx" or ".zip"
            ? CompressionLevel.NoCompression
            : CompressionLevel.Optimal;
        await using var target = await archive.CreateEntry(path, level).OpenAsync(cancellationToken);
        await source.CopyToAsync(target, cancellationToken);
    }
}
