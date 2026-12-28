using System.Security.Cryptography;
using System.Text;
using web.Infrastructure.Documents;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

/// <summary>
/// Bringer et kursus til den nuværende udgave af formatet: tiden får sit eget felt, filerne kommer i kursister/ og underviser/,
/// og Word-dokumenter bliver til Markdown. Henvisninger på slides, i noter og i dokumenterne følger med.
/// </summary>
public static class CourseUpgrader
{
    /// <returns>Hvor mange Word-dokumenter der er konverteret, og stierne på dem, der er ødelagt og er bevaret som de er.</returns>
    public static (int Converted, List<string> Broken) Upgrade(SaveCourseDto course)
    {
        var isOld = course.FormatVersion < CourseFormat.CurrentVersion;
        var wordFiles = course.Files.Where(x => CourseFormat.IsWord(x.CoursePath) && !x.CoursePath.StartsWith(CourseFormat.AssetFolder, StringComparison.Ordinal)).ToList();
        if (!isOld && wordFiles.Count == 0)
        {
            return (0, []);
        }

        // Fra den gamle sti til den nye. Henvisningerne findes med de gamle stier.
        var references = new CourseReferences(course.Files.Select(x => x.CoursePath));
        Dictionary<string, string> moved = new(StringComparer.Ordinal);
        foreach (var file in course.Files.Where(_ => isOld))
        {
            var path = CourseFormat.ToCurrentPath(file.CoursePath);
            moved[file.CoursePath] = path;
            file.CoursePath = path;
        }

        var (converted, broken) = ConvertWordFiles(course, wordFiles, moved);
        string Rewrite(string text) => references.Replace(text, x => moved.GetValueOrDefault(x) ?? (isOld ? CourseFormat.ToCurrentPath(x) : x));
        foreach (var slide in course.Slides)
        {
            if (isOld)
            {
                (slide.Notes, slide.Minutes) = SlideNotes.TakeMinutes(slide.Notes);
            }

            slide.Notes = Rewrite(slide.Notes);
            slide.Html = Rewrite(slide.Html);
        }

        foreach (var (file, markdown) in converted)
        {
            var content = Encoding.UTF8.GetBytes(Rewrite(markdown));
            file.OpenRead = () => new MemoryStream(content, writable: false);
        }

        course.FormatVersion = CourseFormat.CurrentVersion;
        return (converted.Count, broken);
    }

    /// <summary>Laver ét Word-dokument om til Markdown.</summary>
    /// <param name="markdownPath">Hvor dokumentet skal ligge i kurset. Links til billederne passer til den mappe.</param>
    /// <param name="content">Word-filen. Strømmen skal kunne spoles.</param>
    /// <param name="assets">Kursets billeder: hash af indholdet og sti. Nye billeder bliver føjet til.</param>
    /// <param name="paths">Stier, der er i brug, uden forskel på store og små bogstaver.</param>
    /// <returns>Dokumentet og de billeder, kurset ikke havde i forvejen.</returns>
    /// <exception cref="InvalidDataException">Filen er ødelagt.</exception>
    public static (string Markdown, List<SaveCourseFileDto> Images) ConvertWord(string markdownPath, Stream content, Dictionary<string, string> assets, HashSet<string> paths)
    {
        List<SaveCourseFileDto> images = [];
        Dictionary<string, string> added = [];
        var name = Path.GetFileNameWithoutExtension(CourseFormat.NameOf(markdownPath));
        var folder = CourseFormat.DocumentAssetFolder + (name.Length > 60 ? name[..60] : name);
        var toRoot = string.Concat(Enumerable.Repeat("../", markdownPath.Count(x => x == '/')));
        var markdown = DocxConverter.Convert(content, (bytes, extension) =>
        {
            if (!CourseFormat.IsImage("a" + extension) || !CourseDocumentChecker.IsValid("a" + extension, new MemoryStream(bytes)))
            {
                return null;
            }

            var hash = Hash(bytes);
            if (!assets.TryGetValue(hash, out var path) && !added.TryGetValue(hash, out path))
            {
                path = UniquePath($"{folder}/billede-{images.Count + 1:00}{extension}", x => paths.Contains(x) || added.ContainsValue(x));
                added[hash] = path;
                images.Add(new SaveCourseFileDto { CoursePath = path, OpenRead = () => new MemoryStream(bytes, writable: false) });
            }

            return toRoot + path;
        });

        // Først nu: en ødelagt fil må ikke efterlade billeder.
        foreach (var (hash, path) in added)
        {
            assets[hash] = path;
            paths.Add(path);
        }

        return (markdown, images);
    }

    /// <summary>Stien selv, eller den første ledige med -2, -3 … før endelsen.</summary>
    public static string UniquePath(string path, Func<string, bool> isTaken)
    {
        var extension = Path.GetExtension(path);
        var candidate = path;
        for (var i = 2; isTaken(candidate); i++)
        {
            candidate = $"{path[..^extension.Length]}-{i}{extension}";
        }

        return candidate;
    }

    public static string Hash(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    public static string Hash(Stream content) => Convert.ToHexStringLower(SHA256.HashData(content));

    private static (List<(SaveCourseFileDto File, string Markdown)> Converted, List<string> Broken) ConvertWordFiles(
        SaveCourseDto course, List<SaveCourseFileDto> wordFiles, Dictionary<string, string> moved)
    {
        List<(SaveCourseFileDto, string)> converted = [];
        List<string> broken = [];
        if (wordFiles.Count == 0)
        {
            return (converted, broken);
        }

        var paths = course.Files.Select(x => x.CoursePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, string> assets = [];
        foreach (var image in course.Files.Where(x => CourseFormat.KindOf(x.CoursePath) == CourseFileKind.Asset && CourseFormat.IsImage(x.CoursePath)))
        {
            assets.TryAdd(Hash(ReadAll(image)), image.CoursePath);
        }

        foreach (var file in wordFiles)
        {
            var markdownPath = file.CoursePath[..^".docx".Length] + ".md";
            // En arbejdsfil beholder også sin Word-udgave, for kursisterne skal arbejde i den. Har den allerede en Markdown-udgave, er den lavet før.
            var keepsWord = CourseFormat.IsWorkFile(file.CoursePath);
            if (keepsWord && paths.Contains(markdownPath))
            {
                continue;
            }

            markdownPath = UniquePath(markdownPath, paths.Contains);
            try
            {
                var (markdown, images) = ConvertWord(markdownPath, new MemoryStream(ReadAll(file)), assets, paths);
                course.Files.AddRange(images);
                paths.Add(markdownPath);
                var target = file;
                if (keepsWord)
                {
                    target = new SaveCourseFileDto { CoursePath = markdownPath, OpenRead = file.OpenRead, CorrectedAt = file.CorrectedAt };
                    course.Files.Add(target);
                }
                else
                {
                    var old = moved.FirstOrDefault(x => x.Value == file.CoursePath).Key ?? file.CoursePath;
                    moved[old] = markdownPath;
                    file.CoursePath = markdownPath;
                }

                converted.Add((target, markdown));
            }
            catch (InvalidDataException)
            {
                broken.Add(file.CoursePath);
            }
        }

        return (converted, broken);
    }

    private static byte[] ReadAll(SaveCourseFileDto file)
    {
        using var source = file.OpenRead();
        using var buffer = new MemoryStream();
        source.CopyTo(buffer);
        return buffer.ToArray();
    }
}
