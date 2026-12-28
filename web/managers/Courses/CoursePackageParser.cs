using System.IO.Compression;
using System.Text;
using System.Text.Json;
using web.Infrastructure.Documents;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

/// <summary>Læser og kontrollerer ét kursus. Reglerne står i documents/undervisnings-instructions.md.</summary>
public static class CoursePackageParser
{
    private const string Manifest = "course.json";
    private const long MaxTextBytes = 5 * 1024 * 1024;
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
    private static readonly string[] CourseFields = ["schemaVersion", "id", "title", "description", "category", "durationMinutes", "cover", "slides"];
    private static readonly string[] SlideFields = ["file", "title", "minutes", "notes"];

    public static ParsedCourse Parse(CoursePackage package)
    {
        var result = new ParsedCourse();
        var (errors, warnings, course) = (result.Report.Errors, result.Report.Warnings, result.Course);
        course.Slug = package.FolderName;

        if (!CourseFormat.IsValidSlug(package.FolderName))
        {
            errors.Add($"Mappens navn er ikke et gyldigt kursus-ID: {package.FolderName}. Brug kun små bogstaver fra a til z, tal og bindestreger.");
        }

        CheckPaths(package, errors);
        ReadManifest(package, course, errors, warnings);
        var version = course.FormatVersion;
        FillCounts(result);
        if (errors.Count > 0)
        {
            return result;
        }

        foreach (var path in package.Files.Keys.Where(x => CourseFormat.IsContent(x, version)).Order(StringComparer.Ordinal))
        {
            if (!IsReadable(package, path))
            {
                errors.Add($"{path} er ødelagt i ZIP-filen og kan ikke læses.");
            }

            course.Files.Add(new SaveCourseFileDto { CoursePath = path, OpenRead = () => package.OpenRead(path) });
        }

        if (errors.Count > 0)
        {
            return result;
        }

        // Filer uden for formatets mapper findes ud fra stierne i ZIP-filen, før de får nye navne.
        var slideFiles = course.Slides.Select(x => x.FilePath).ToHashSet(StringComparer.Ordinal);
        var unknown = package.Files.Keys.Where(x => x != Manifest && !CourseFormat.IsContent(x, version) && !slideFiles.Contains(x)).ToList();

        (result.Report.ConvertedCount, var broken) = CourseUpgrader.Upgrade(course);
        result.Report.IsUpgraded = version < CourseFormat.CurrentVersion;
        FillCounts(result);
        AddList(errors, "Stier, der er for lange i den nye mappestruktur", course.Files.Select(x => x.CoursePath).Where(x => x.Length > CourseFormat.MaxPathLength));
        if (errors.Count == 0)
        {
            AddWarnings(result);
            AddList(warnings, "Word-filer, som er ødelagt og ikke er lavet om til Markdown", broken);
            AddList(warnings, "Filer, som ikke hører til i et kursus og ikke kommer med", unknown);
        }

        return result;
    }

    private static void CheckPaths(CoursePackage package, List<string> errors)
    {
        if (package.Files.Count > CourseLimits.MaxFilesPerCourse)
        {
            errors.Add($"Kurset har {package.Files.Count} filer. Det må højst have {CourseLimits.MaxFilesPerCourse}.");
        }

        var invalid = package.Files.Keys.Where(x => !CourseFormat.IsValidPath(x)).ToList();
        var unsafePaths = invalid.Where(x => x.Contains(':') || x.Split('/').Any(part => part is "" or "." or "..")).ToList();
        var tooLong = invalid.Except(unsafePaths).Where(x => x.Length > CourseFormat.MaxPathLength).ToList();
        var badNames = invalid.Except(unsafePaths).Except(tooLong).ToList();
        AddList(errors, "Usikre stier", unsafePaths);
        AddList(errors, $"Stier på over {CourseFormat.MaxPathLength} tegn", tooLong);
        AddList(errors, "Filnavne med mellemrum, æ, ø, å eller andre specialtegn", badNames);
        AddList(errors, "Den samme sti findes flere gange", package.DuplicatePaths);
    }

    private static void ReadManifest(CoursePackage package, SaveCourseDto course, List<string> errors, List<string> warnings)
    {
        if (!package.Files.ContainsKey(Manifest))
        {
            errors.Add("course.json mangler i kursusmappen.");
            return;
        }

        if (!TryReadText(package, Manifest, CourseLimits.MaxManifestBytes, out var json, out var readError))
        {
            errors.Add(readError);
            return;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            errors.Add($"course.json er ikke gyldig JSON (linje {ex.LineNumber + 1}).");
            return;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                errors.Add("course.json skal være et JSON-objekt.");
                return;
            }

            var version = WholeNumber(root, "schemaVersion");
            if (version is null or < 1 or > CourseFormat.CurrentVersion)
            {
                errors.Add($"schemaVersion i course.json skal være tallet {CourseFormat.CurrentVersion} (eller 1 for et ældre kursus).");
            }

            course.FormatVersion = version ?? CourseFormat.CurrentVersion;
            AddList(warnings, "Ukendte felter i course.json, som ikke kommer med", root.EnumerateObject().Select(x => x.Name).Except(CourseFields));
            var id = Property(root, "id") is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
            if (id != package.FolderName)
            {
                errors.Add(id is null ? "id mangler i course.json." : $"Mappen hedder {package.FolderName}, men id i course.json er {id}. De skal være ens.");
            }

            course.Title = Text(root, "title", "title i course.json", CourseFormat.MaxTitleLength, required: true, errors);
            course.Description = Text(root, "description", "description i course.json", CourseFormat.MaxDescriptionLength, required: false, errors);
            course.Category = Text(root, "category", "category i course.json", CourseFormat.MaxCategoryLength, required: true, errors);
            if (WholeNumber(root, "durationMinutes") is { } duration and >= 0)
            {
                course.DurationMinutes = duration;
            }
            else
            {
                errors.Add("durationMinutes i course.json skal være et helt tal, som ikke er negativt.");
            }

            ReadCover(root, course, errors);
            ReadSlides(package, root, course, errors, warnings);
        }
    }

    private static void ReadCover(JsonElement root, SaveCourseDto course, List<string> errors)
    {
        if (Property(root, "cover") is not { } cover || cover.ValueKind == JsonValueKind.Null)
        {
            return;
        }

        var path = cover.ValueKind == JsonValueKind.String ? cover.GetString() : null;
        if (path is null || !CourseFormat.IsValidPath(path) || !path.StartsWith(CourseFormat.AssetFolder, StringComparison.Ordinal) || !CourseFormat.IsImage(path))
        {
            errors.Add("cover i course.json skal være et billede i assets/ (PNG, JPG, WebP eller GIF) eller null.");
            return;
        }

        course.CoverPath = path;
    }

    private static void ReadSlides(CoursePackage package, JsonElement root, SaveCourseDto course, List<string> errors, List<string> warnings)
    {
        if (Property(root, "slides") is not { ValueKind: JsonValueKind.Array } slides || slides.GetArrayLength() == 0)
        {
            errors.Add("slides i course.json skal være en liste med mindst ét slide.");
            return;
        }

        HashSet<string> seen = [];
        HashSet<string> unknownFields = [];
        var number = 0;
        foreach (var item in slides.EnumerateArray())
        {
            number++;
            if (item.ValueKind != JsonValueKind.Object)
            {
                errors.Add($"Slide {number} i course.json skal være et objekt med file, title, minutes og notes.");
                continue;
            }

            unknownFields.UnionWith(item.EnumerateObject().Select(x => x.Name).Except(SlideFields));
            var slide = new CourseSlideDto
            {
                Number = number,
                Title = Text(item, "title", $"title på slide {number}", CourseFormat.MaxTitleLength, required: true, errors),
                Notes = Text(item, "notes", $"notes på slide {number}", CourseFormat.MaxNotesLength, required: false, errors)
            };
            course.Slides.Add(slide);
            if (course.FormatVersion >= CourseFormat.CurrentVersion && Property(item, "minutes") is { ValueKind: not JsonValueKind.Null } minutes)
            {
                if (minutes.ValueKind == JsonValueKind.Number && minutes.TryGetDouble(out var planned) && planned is >= 0 and <= CourseFormat.MaxSlideMinutes)
                {
                    slide.Minutes = planned;
                }
                else
                {
                    errors.Add($"minutes på slide {number} skal være et tal fra 0 til {CourseFormat.MaxSlideMinutes} eller null.");
                }
            }

            var file = Property(item, "file") is { ValueKind: JsonValueKind.String } value ? value.GetString()! : string.Empty;
            if (!CourseFormat.IsValidPath(file) || !file.StartsWith(CourseFormat.SlideFolder, StringComparison.Ordinal) || !file.EndsWith(".html", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"file på slide {number} skal være en .html-fil i slides/.");
            }
            else if (!seen.Add(file))
            {
                errors.Add($"Slide {number}: {file} er brugt til flere slides.");
            }
            else if (!package.Files.ContainsKey(file))
            {
                errors.Add($"Slide {number}: {file} mangler i kursusmappen.");
            }
            else if (!TryReadText(package, file, CourseLimits.MaxSlideBytes, out var html, out var readError))
            {
                errors.Add($"Slide {number}: {readError}");
            }
            else if (html.Length > CourseFormat.MaxHtmlLength)
            {
                errors.Add($"Slide {number}: {file} er på over {CourseFormat.MaxHtmlLength:N0} tegn.");
            }
            else
            {
                slide.FilePath = file;
                slide.Html = html;
            }
        }

        AddList(warnings, "Ukendte felter på slides i course.json, som ikke kommer med", unknownFields);
    }

    private static void FillCounts(ParsedCourse result)
    {
        var kinds = result.Course.Files.Select(x => CourseFormat.KindOf(x.CoursePath)).ToList();
        result.Report.Title = result.Course.Title;
        result.Report.Category = result.Course.Category;
        result.Report.DurationMinutes = result.Course.DurationMinutes;
        result.Report.PlannedSlideMinutes = result.Course.Slides.Sum(x => x.Minutes ?? 0);
        result.Report.SlideCount = result.Course.Slides.Count;
        result.Report.AssetCount = kinds.Count(x => x == CourseFileKind.Asset);
        result.Report.StudentFileCount = kinds.Count(x => x == CourseFileKind.Student);
        result.Report.InstructorFileCount = kinds.Count(x => x == CourseFileKind.Instructor);
    }

    private static void AddWarnings(ParsedCourse result)
    {
        var course = result.Course;
        var warnings = result.Report.Warnings;
        var paths = course.Files.Select(x => x.CoursePath).ToHashSet(StringComparer.Ordinal);
        var references = new CourseReferences(paths);
        HashSet<string> used = [];

        if (course.CoverPath is not null)
        {
            used.Add(course.CoverPath);
            if (!paths.Contains(course.CoverPath))
            {
                warnings.Add($"Forsiden {course.CoverPath} mangler.");
            }
        }

        AddList(warnings, "Slides uden tid (minutes)", course.Slides.Where(x => x.Minutes is null).Select(x => x.Number.ToString()));
        AddList(warnings, "Slides med linjen \"Tid: N min.\" i noterne. Tiden hører til i minutes", course.Slides.Where(x => SlideNotes.HasTimeLine(x.Notes)).Select(x => x.Number.ToString()));
        if (result.Report.PlannedSlideMinutes > course.DurationMinutes)
        {
            warnings.Add($"Slidernes tider er tilsammen {result.Report.PlannedSlideMinutes:0.#} minutter, men kurset varer {course.DurationMinutes}.");
        }

        List<string> beside = [], withoutPlace = [], outside = [];
        foreach (var slide in course.Slides)
        {
            var name = $"Slide {slide.Number}";
            var rendered = SlideRenderer.Render(slide.Html, x => paths.Contains(x) ? x : null);
            if (rendered.HasContentBesideFrames) beside.Add(slide.Number.ToString());
            if (rendered.HasFrameWithoutPlace) withoutPlace.Add(slide.Number.ToString());
            if (rendered.HasFrameOutside) outside.Add(slide.Number.ToString());
            AddList(warnings, $"{name} har indhold, som ikke bliver vist", rendered.Removed);
            AddList(warnings, $"{name} bruger billeder eller video, som mangler eller ikke kan vises", rendered.MissingAssets.Select(x => x.Length == 0 ? "et billede uden data-asset" : x));
            used.UnionWith(rendered.Assets);

            var found = references.Find(SlideNotes.WithoutUrls(rendered.Text)).Concat(references.Find(SlideNotes.WithoutUrls(slide.Notes))).ToList();
            AddList(warnings, $"{name} henviser til noget, der ikke findes", found.Where(x => x.IsMissing).Select(x => x.Text));
            used.UnionWith(found.Select(x => x.FilePath).OfType<string>());
        }

        AddList(warnings, "Slides med både rammer og indhold uden for rammerne. Det bliver vist oven i hinanden", beside);
        AddList(warnings, "Slides med rammer uden gyldig data-x, data-y, data-w og data-h", withoutPlace);
        AddList(warnings, "Slides med rammer, der går ud over kanten på 1280 x 720", outside);

        foreach (var file in course.Files.Where(x => CourseFormat.IsDocument(x.CoursePath) && CourseFormat.IsMarkdown(x.CoursePath)))
        {
            var images = MarkdownDocument.Assets(ReadMarkdown(file));
            used.UnionWith(images);
            AddList(warnings, $"{file.CoursePath} bruger billeder, som mangler", images.Where(x => !paths.Contains(x)));
        }

        var assets = paths.Where(x => CourseFormat.KindOf(x) == CourseFileKind.Asset).ToList();
        AddList(warnings, "Filer i assets/, som ikke kan vises", assets.Where(x => !CourseFormat.IsMedia(x)));
        AddList(warnings, "Filer i assets/, som ikke bruges", assets.Where(x => CourseFormat.IsMedia(x) && !used.Contains(x)));
        AddList(warnings, "Øvelsesark, som ikke er nævnt på slides eller i noter",
            paths.Where(x => CourseFormat.IsExerciseSheet(x) && !used.Contains(x)));

        string[] required = [CourseFormat.StudentMaterial, CourseFormat.InstructorGuide];
        AddList(warnings, "Materialer, der mangler", required.Where(x => !paths.Contains(x)));
    }

    private static string ReadMarkdown(SaveCourseFileDto file)
    {
        using var reader = new StreamReader(file.OpenRead(), Encoding.UTF8);
        var buffer = new char[MaxTextBytes];
        return new string(buffer, 0, reader.ReadBlock(buffer));
    }

    private static bool IsReadable(CoursePackage package, string path)
    {
        try
        {
            using var stream = package.OpenRead(path);
            stream.CopyTo(Stream.Null);
            return true;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or NotSupportedException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static bool TryReadText(CoursePackage package, string path, int maxBytes, out string text, out string error)
    {
        (text, error) = (string.Empty, string.Empty);
        if (package.Files[path].Length > maxBytes)
        {
            error = $"{path} er for stor.";
            return false;
        }

        try
        {
            using var stream = package.OpenRead(path);
            using var buffer = new MemoryStream();
            stream.CopyTo(buffer);
            text = StrictUtf8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length).TrimStart('\uFEFF');
            return true;
        }
        catch (DecoderFallbackException)
        {
            error = $"{path} er ikke gemt som UTF-8.";
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or NotSupportedException or ArgumentOutOfRangeException)
        {
            error = $"{path} er ødelagt i ZIP-filen og kan ikke læses.";
        }

        return false;
    }

    private static JsonElement? Property(JsonElement element, string name) => element.TryGetProperty(name, out var value) ? value : null;

    // 60 og 60.0 er det samme hele tal i JSON.
    private static int? WholeNumber(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.Number } value && value.TryGetDecimal(out var number) &&
        number == decimal.Truncate(number) && number is >= int.MinValue and <= int.MaxValue ? (int)number : null;

    private static string Text(JsonElement element, string name, string label, int maxLength, bool required, List<string> errors)
    {
        if (Property(element, name) is not { ValueKind: JsonValueKind.String } value)
        {
            errors.Add($"{label} mangler eller er ikke en tekst.");
            return string.Empty;
        }

        var text = value.GetString()!;
        if (required && string.IsNullOrWhiteSpace(text))
        {
            errors.Add($"{label} er tom.");
        }
        else if (text.Length > maxLength)
        {
            errors.Add($"{label} er på {text.Length:N0} tegn. Den må højst være på {maxLength:N0}.");
            return string.Empty;
        }

        return text;
    }

    private static void AddList(List<string> target, string label, IEnumerable<string> items)
    {
        const int max = 10;
        var list = items.Distinct().ToList();
        if (list.Count > 0)
        {
            target.Add($"{label}: {string.Join(", ", list.Take(max))}{(list.Count > max ? $" og {list.Count - max} mere" : string.Empty)}.");
        }
    }
}
