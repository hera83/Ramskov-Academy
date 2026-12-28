using System.Text;
using web.Extensions;
using web.Infrastructure.Documents;
using web.Infrastructure.Slides;
using web.Managers.CourseMaterials.Dtos;
using web.Managers.CourseMaterials.Interfaces;
using web.Managers.Courses;
using web.Managers.Courses.Dtos;
using web.Repositories.Courses.Dtos;
using web.Repositories.Courses.Interfaces;

namespace web.Managers.CourseMaterials;

/// <summary>Kursets dokumenter som filer og mapper. Får en fil en ny sti, følger henvisningerne på slides, i noter og i dokumenterne med.</summary>
public class CourseMaterialManager(ICourseRepository courseRepository, ILogger<CourseMaterialManager> logger) : ICourseMaterialManager
{
    public async Task<CourseDownloadDto?> DownloadAsync(string slug, IReadOnlyCollection<string> paths, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course || Select(course, paths) is not { Files.Count: > 0 } selected)
        {
            return null;
        }

        return new CourseDownloadDto
        {
            FileName = paths.Count == 1 ? $"{CourseFormat.NameOf(paths.Single())}.zip" : $"{slug}-materialer.zip",
            Content = await CoursePackageWriter.CreateTemporaryZipAsync(async archive =>
            {
                foreach (var file in selected.Files)
                {
                    // Navnene i ZIP-filen begynder ved det, der er valgt, og ikke ved kursets rod.
                    var root = CourseFormat.ParentOf(paths.First(x => IsIn(file.CoursePath, x)));
                    await using var source = courseRepository.OpenRead(file);
                    await CoursePackageWriter.WriteEntryAsync(archive, file.CoursePath[(root.Length == 0 ? 0 : root.Length + 1)..], source, cancellationToken);
                }
            }, cancellationToken)
        };
    }

    public async Task<ChangedMaterialDto> UploadAsync(string slug, string folder, CourseUploadDto upload, UploadConflict conflict, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course || !IsFolder(course, folder))
        {
            return Result(CourseMaterialResult.NotFound);
        }

        if (ToPath(folder, upload.FileName) is not { } path)
        {
            return Result(CourseMaterialResult.InvalidName);
        }

        if (Check(path, upload) is { } problem)
        {
            return Result(problem);
        }

        // Et Word-dokument bliver til Markdown. Er det en arbejdsfil, bliver originalen også (CourseUpgrader).
        var isWord = CourseFormat.IsWord(path);
        var target = isWord ? path[..^".docx".Length] + ".md" : path;
        var keepsWord = isWord && CourseFormat.IsWorkFile(path);
        var existing = Find(course, target) ?? (keepsWord ? Find(course, path) : null);
        if (existing is not null && conflict == UploadConflict.Ask)
        {
            return Result(CourseMaterialResult.AlreadyExists, existing.CoursePath);
        }

        // Slides og course.json tæller med, så kurset stadig kan uploades igen som ZIP.
        if (course.Files.Count + course.Slides.Count + 2 >= CourseLimits.MaxFilesPerCourse)
        {
            return Result(CourseMaterialResult.TooManyFiles);
        }

        if (conflict != UploadConflict.Replace)
        {
            target = CourseUpgrader.UniquePath(target, x => IsTaken(course, x) || (keepsWord && IsTaken(course, Path.ChangeExtension(x, ".docx"))));
            path = isWord ? Path.ChangeExtension(target, ".docx") : target;
        }

        var changes = new UpdateCourseFilesDto();
        if (keepsWord)
        {
            Put(course, changes, path, upload.OpenRead);
        }

        if (!isWord)
        {
            Put(course, changes, target, upload.OpenRead);
        }
        else if (!TryConvert(course, changes, target, upload, out var markdown))
        {
            return Result(CourseMaterialResult.Invalid);
        }
        else
        {
            Put(course, changes, target, () => ToStream(markdown));
        }

        return await SaveAsync(course, changes, [], target, "uploaded", userId, cancellationToken, isWord);
    }

    public async Task<ChangedMaterialDto> ReplaceAsync(string slug, string path, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetBySlugAsync(slug, cancellationToken);
        if (course?.Files.FirstOrDefault(x => x.CoursePath == path && CourseFormat.IsDocument(path)) is not { } file)
        {
            return Result(CourseMaterialResult.NotFound);
        }

        var isConverted = CourseFormat.IsMarkdown(path) && CourseFormat.IsWord(upload.FileName);
        if (!isConverted && !Path.GetExtension(upload.FileName).Equals(Path.GetExtension(path), StringComparison.OrdinalIgnoreCase))
        {
            return Result(CourseMaterialResult.DifferentType, path);
        }

        if (Check(upload.FileName, upload) is { } problem)
        {
            return Result(problem);
        }

        var changes = new UpdateCourseFilesDto();
        if (!isConverted)
        {
            Put(course, changes, file.CoursePath, upload.OpenRead);
        }
        else if (TryConvert(course, changes, file.CoursePath, upload, out var markdown))
        {
            Put(course, changes, file.CoursePath, () => ToStream(markdown));
        }
        else
        {
            return Result(CourseMaterialResult.Invalid);
        }

        return await SaveAsync(course, changes, [], path, "replaced", userId, cancellationToken, isConverted);
    }

    public async Task<ChangedMaterialDto> SaveTextAsync(Guid fileId, string text, string version, Guid? userId, CancellationToken cancellationToken = default)
    {
        var course = await courseRepository.GetByFileIdAsync(fileId, cancellationToken);
        if (course?.Files.FirstOrDefault(x => x.Id == fileId && CourseFormat.IsDocument(x.CoursePath) && CourseFormat.IsMarkdown(x.CoursePath)) is not { } file)
        {
            return Result(CourseMaterialResult.NotFound);
        }

        if (file.ContentVersion != version)
        {
            return Result(CourseMaterialResult.Changed);
        }

        if (text.Length > CourseLimits.MaxMarkdownBytes)
        {
            return Result(CourseMaterialResult.TooLarge);
        }

        var changes = new UpdateCourseFilesDto();
        var markdown = text.ReplaceLineEndings("\n").TrimEnd() + "\n";
        Put(course, changes, file.CoursePath, () => ToStream(markdown));
        return await SaveAsync(course, changes, [], file.CoursePath, "edited", userId, cancellationToken);
    }

    public async Task<ChangedMaterialDto> CreateFolderAsync(string slug, string parent, string name, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course || !IsFolder(course, parent))
        {
            return Result(CourseMaterialResult.NotFound);
        }

        if (ToFolderPath(parent, name) is not { } path)
        {
            return Result(CourseMaterialResult.InvalidName);
        }

        if (IsTaken(course, path))
        {
            return Result(CourseMaterialResult.AlreadyExists, path);
        }

        return await SaveAsync(course, new UpdateCourseFilesDto { Folders = [path] }, [], path, "created", userId, cancellationToken);
    }

    public async Task<ChangedMaterialDto> RenameAsync(string slug, string path, string name, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course || Select(course, [path]) is not { } selected)
        {
            return Result(CourseMaterialResult.NotFound);
        }

        var isFile = selected.Folders.Count == 0;
        var parent = CourseFormat.ParentOf(path);
        if ((isFile ? ToPath(parent, name) : ToFolderPath(parent, name)) is not { } target)
        {
            return Result(CourseMaterialResult.InvalidName);
        }

        if (isFile && !Path.GetExtension(target).Equals(Path.GetExtension(path), StringComparison.OrdinalIgnoreCase))
        {
            return Result(CourseMaterialResult.DifferentType, path);
        }

        return await MoveAsync(course, selected, new Dictionary<string, string> { [path] = target }, target, "renamed", userId, cancellationToken);
    }

    public async Task<ChangedMaterialDto> MoveAsync(string slug, IReadOnlyCollection<string> paths, string folder, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course || !IsFolder(course, folder) || Select(course, paths) is not { } selected)
        {
            return Result(CourseMaterialResult.NotFound);
        }

        if (paths.Any(x => IsIn(folder, x)))
        {
            return Result(CourseMaterialResult.IntoItself);
        }

        var targets = paths.ToDictionary(x => x, x => $"{folder}/{CourseFormat.NameOf(x)}");
        return await MoveAsync(course, selected, targets, folder, "moved", userId, cancellationToken);
    }

    public async Task<ChangedMaterialDto> DeleteAsync(string slug, IReadOnlyCollection<string> paths, Guid? userId, CancellationToken cancellationToken = default)
    {
        if (await courseRepository.GetBySlugAsync(slug, cancellationToken) is not { } course || Select(course, paths) is not { } selected)
        {
            return Result(CourseMaterialResult.NotFound);
        }

        var changes = new UpdateCourseFilesDto { Deleted = [.. selected.Files.Select(x => x.Id)] };
        var gone = selected.Folders.ToDictionary(x => x, _ => (string?)null);
        return await SaveAsync(course, changes, gone, string.Join(", ", paths), "deleted", userId, cancellationToken);
    }

    private async Task<ChangedMaterialDto> MoveAsync(CourseDto course, Selection selected, Dictionary<string, string> targets, string path, string action, Guid? userId, CancellationToken cancellationToken)
    {
        Dictionary<string, string?> moved = [];
        foreach (var old in selected.Files.Select(x => x.CoursePath).Concat(selected.Folders))
        {
            var root = targets.Keys.First(x => IsIn(old, x));
            moved[old] = targets[root] + old[root.Length..];
        }

        var stays = course.Files.Select(x => x.CoursePath).Concat(Folders(course)).Where(x => !moved.ContainsKey(x)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (moved.Values.FirstOrDefault(x => stays.Contains(x!)) is { } taken)
        {
            return Result(CourseMaterialResult.AlreadyExists, taken);
        }

        if (moved.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count() < moved.Count)
        {
            return Result(CourseMaterialResult.AlreadyExists, path);
        }

        // Fx må .gitignore kun ligge i en undermappe, og stien må ikke blive for lang.
        if (moved.Values.Any(x => !CourseFormat.IsValidPath(x)))
        {
            return Result(CourseMaterialResult.InvalidName);
        }

        var changes = new UpdateCourseFilesDto { Paths = selected.Files.Where(x => moved[x.CoursePath] != x.CoursePath).ToDictionary(x => x.Id, x => moved[x.CoursePath]!) };
        return await SaveAsync(course, changes, moved, path, action, userId, cancellationToken);
    }

    /// <param name="course">Kurset, som det er nu.</param>
    /// <param name="changes">Ændringerne. Folders er kun de nye mapper.</param>
    /// <param name="moved">Gammel og ny sti for filer og mapper. Null for en mappe, der er slettet.</param>
    /// <param name="path">Det, der er ændret, til svaret og loggen.</param>
    private async Task<ChangedMaterialDto> SaveAsync(CourseDto course, UpdateCourseFilesDto changes, Dictionary<string, string?> moved, string path, string action,
        Guid? userId, CancellationToken cancellationToken, bool isConverted = false)
    {
        var after = course.Files.Where(x => !changes.Deleted.Contains(x.Id)).Select(x => changes.Paths.GetValueOrDefault(x.Id, x.CoursePath))
            .Concat(changes.Added.Select(x => x.CoursePath)).ToHashSet(StringComparer.Ordinal);

        // En mappe forsvinder kun, når den bliver slettet, og ikke når dens sidste fil gør.
        var folders = Folders(course).Select(x => moved.TryGetValue(x, out var target) ? target : x).OfType<string>().Concat(changes.Folders ?? []);
        changes.Folders = [.. CourseFormat.FoldersIn([], folders).Except(CourseFormat.FoldersIn(after, []))];

        await FollowAsync(course, changes, after, cancellationToken);
        await RemoveUnusedImagesAsync(course, changes, cancellationToken);
        if (!await courseRepository.UpdateFilesAsync(course.Slug, changes, cancellationToken))
        {
            return Result(CourseMaterialResult.Changed);
        }

        logger.LogInformation("Material {Path} in course {Slug} was {Action} by user {UserId}", path, course.Slug, action, userId);
        return new ChangedMaterialDto { Result = CourseMaterialResult.Success, Path = path, IsConverted = isConverted };
    }

    /// <summary>Retter henvisningerne på slides, i noter og i dokumenterne, når filer har fået en ny sti, eller et navn ikke længere er entydigt.</summary>
    private async Task FollowAsync(CourseDto course, UpdateCourseFilesDto changes, HashSet<string> after, CancellationToken cancellationToken)
    {
        if (changes.Paths.Count + changes.Added.Count == 0)
        {
            return;
        }

        var paths = course.Files.Where(x => changes.Paths.ContainsKey(x.Id)).ToDictionary(x => x.CoursePath, x => changes.Paths[x.Id]);
        foreach (var folder in Folders(course))
        {
            // En mappe er flyttet, når alle dens filer er flyttet samme vej.
            var files = course.Files.Where(x => IsIn(x.CoursePath, folder)).ToList();
            var targets = files.Select(x => paths.TryGetValue(x.CoursePath, out var target) && target.EndsWith(x.CoursePath[folder.Length..], StringComparison.Ordinal)
                ? target[..^(x.CoursePath.Length - folder.Length)] : folder).Distinct().ToList();
            if (targets is [var only] && only != folder)
            {
                paths[folder] = only;
            }
        }

        string NewPath(string old) => paths.GetValueOrDefault(old, old);
        var references = new CourseReferences(course.Files.Select(x => x.CoursePath));
        var next = new CourseReferences(after);
        changes.SlidesVersion = course.SlidesVersion;
        foreach (var slide in course.Slides)
        {
            var html = references.Replace(slide.Html, NewPath, next);
            var notes = references.Replace(slide.Notes, NewPath, next);
            if (html != slide.Html || notes != slide.Notes)
            {
                changes.Slides.Add(new CourseSlideDto { Number = slide.Number, Html = html, Notes = notes });
            }
        }

        var before = course.Files.Select(x => x.CoursePath).ToHashSet(StringComparer.Ordinal);
        foreach (var file in MarkdownFiles(course).Where(x => !changes.Contents.ContainsKey(x.Id)))
        {
            var old = await courseRepository.ReadTextAsync(file, cancellationToken);
            var text = references.Replace(MarkdownDocument.MoveLinks(old, file.CoursePath, before.Contains, NewPath), NewPath, next);
            if (text != old)
            {
                // Kun stierne er nye, så dokumentet tæller ikke som rettet.
                changes.Contents[file.Id] = new SaveCourseFileDto { CoursePath = NewPath(file.CoursePath), OpenRead = () => ToStream(text), CorrectedAt = file.CorrectedAt };
            }
        }
    }

    /// <summary>Billeder fra et dokument ligger for sig. De slettes sammen med det sidste dokument, der bruger dem.</summary>
    private async Task RemoveUnusedImagesAsync(CourseDto course, UpdateCourseFilesDto changes, CancellationToken cancellationToken)
    {
        HashSet<string> candidates = [];
        HashSet<string> used = [.. changes.Added.Select(x => x.CoursePath)];
        foreach (var file in MarkdownFiles(course))
        {
            var isDeleted = changes.Deleted.Contains(file.Id);
            var replacement = changes.Contents.GetValueOrDefault(file.Id);
            var current = MarkdownDocument.Assets(await courseRepository.ReadTextAsync(file, cancellationToken));
            if (isDeleted || replacement is not null) candidates.UnionWith(current);
            if (!isDeleted) used.UnionWith(replacement is null ? current : MarkdownDocument.Assets(await ReadAsync(replacement.OpenRead, cancellationToken)));
        }

        foreach (var added in changes.Added.Where(x => CourseFormat.IsMarkdown(x.CoursePath)))
        {
            used.UnionWith(MarkdownDocument.Assets(await ReadAsync(added.OpenRead, cancellationToken)));
        }

        used.UnionWith(course.Slides.SelectMany(x => SlideRenderer.Render(x.Html, _ => null).Assets));
        changes.Deleted.UnionWith(course.Files
            .Where(x => x.CoursePath.StartsWith(CourseFormat.DocumentAssetFolder, StringComparison.Ordinal) && x.CoursePath != course.CoverPath &&
                candidates.Contains(x.CoursePath) && !used.Contains(x.CoursePath))
            .Select(x => x.Id));
    }

    private bool TryConvert(CourseDto course, UpdateCourseFilesDto changes, string path, CourseUploadDto upload, out string markdown)
    {
        Dictionary<string, string> assets = [];
        foreach (var image in course.Files.Where(x => x.Kind == CourseFileKind.Asset && CourseFormat.IsImage(x.CoursePath)))
        {
            using var source = courseRepository.OpenRead(image);
            assets.TryAdd(CourseUpgrader.Hash(source), image.CoursePath);
        }

        try
        {
            using var content = upload.OpenRead();
            (markdown, var images) = CourseUpgrader.ConvertWord(path, content, assets, course.Files.Select(x => x.CoursePath).ToHashSet(StringComparer.OrdinalIgnoreCase));
            changes.Added.AddRange(images);
            return true;
        }
        catch (InvalidDataException)
        {
            markdown = string.Empty;
            return false;
        }
    }

    // Ny fil eller nyt indhold i den, der har stien.
    private static void Put(CourseDto course, UpdateCourseFilesDto changes, string path, Func<Stream> openRead)
    {
        var file = new SaveCourseFileDto { CoursePath = path, OpenRead = openRead, CorrectedAt = DateTime.UtcNow };
        if (Find(course, path) is { } existing) changes.Contents[existing.Id] = file;
        else changes.Added.Add(file);
    }

    private static CourseMaterialResult? Check(string fileName, CourseUploadDto upload)
    {
        using var stream = upload.OpenRead();
        return stream.Length == 0 ? CourseMaterialResult.Empty
            : stream.Length > (CourseFormat.IsMarkdown(fileName) ? CourseLimits.MaxMarkdownBytes : CourseLimits.MaxDocumentBytes) ? CourseMaterialResult.TooLarge
            : CourseDocumentChecker.IsValid(fileName, stream) ? null : CourseMaterialResult.Invalid;
    }

    /// <summary>Filens sti. Et navn, formatet ikke tillader, bliver lavet om. Null, når der ikke er noget tilbage, eller stien er for lang.</summary>
    private static string? ToPath(string folder, string fileName)
    {
        var name = CourseFormat.IsValidPath($"{folder}/{fileName}") && !fileName.Contains('/') ? fileName : fileName.ToSafeFileName();
        return name.Length > 0 && CourseFormat.IsValidPath($"{folder}/{name}") ? $"{folder}/{name}" : null;
    }

    private static string? ToFolderPath(string parent, string name) => ToPath(parent, CourseFormat.IsValidPath($"{parent}/{name}") ? name : name.Replace('.', '-'));

    private static bool IsIn(string path, string folder) => path == folder || path.StartsWith(folder + "/", StringComparison.Ordinal);

    private static bool IsFolder(CourseDto course, string path) => path + "/" is CourseFormat.StudentFolder or CourseFormat.InstructorFolder || Folders(course).Contains(path);

    private static SortedSet<string> Folders(CourseDto course) => CourseFormat.FoldersIn(course.Files.Select(x => x.CoursePath), course.Folders);

    private static IEnumerable<CourseFileDto> MarkdownFiles(CourseDto course) =>
        course.Files.Where(x => CourseFormat.IsDocument(x.CoursePath) && CourseFormat.IsMarkdown(x.CoursePath));

    // Uden forskel på store og små bogstaver, fordi Windows heller ikke skelner, når kurset pakkes ud.
    private static CourseFileDto? Find(CourseDto course, string path) => course.Files.FirstOrDefault(x => x.CoursePath.Equals(path, StringComparison.OrdinalIgnoreCase));

    private static bool IsTaken(CourseDto course, string path) =>
        Find(course, path) is not null || Folders(course).Contains(path, StringComparer.OrdinalIgnoreCase);

    /// <summary>De valgte filer og mapper med alt indhold. Null, når en af stierne ikke findes.</summary>
    private static Selection? Select(CourseDto course, IReadOnlyCollection<string> paths)
    {
        var folders = Folders(course);
        var documents = course.Files.Where(x => CourseFormat.IsDocument(x.CoursePath)).ToList();
        return paths.Count == 0 || paths.Any(path => !folders.Contains(path) && !documents.Any(x => x.CoursePath == path)) ? null
            : new Selection([.. documents.Where(x => paths.Any(path => IsIn(x.CoursePath, path)))], [.. folders.Where(x => paths.Any(path => IsIn(x, path)))]);
    }

    private static MemoryStream ToStream(string text) => new(Encoding.UTF8.GetBytes(text), writable: false);

    private static async Task<string> ReadAsync(Func<Stream> openRead, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(openRead(), Encoding.UTF8);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private static ChangedMaterialDto Result(CourseMaterialResult result, string path = "") => new() { Result = result, Path = path };

    private sealed record Selection(List<CourseFileDto> Files, List<string> Folders);
}
