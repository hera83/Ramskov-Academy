using web.Extensions;
using web.Infrastructure.Documents;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Dtos;

namespace web.ViewModels.Courses;

public static class CoursesViewModelMapper
{
    /// <param name="course">Kurset.</param>
    /// <param name="assetUrl">Adressen, hvor et billede eller en video vises.</param>
    public static DetailsCoursesViewModel ToDetailsCoursesViewModel(this CourseDto course, Func<Guid, string?> assetUrl)
    {
        var files = course.Files.ToDictionary(x => x.CoursePath, x => x.Id);
        var references = new CourseReferences(files.Keys);
        return new DetailsCoursesViewModel
        {
            Slug = course.Slug,
            Title = course.Title,
            Category = course.Category,
            DurationMinutes = course.DurationMinutes,
            SlidesVersion = course.SlidesVersion,
            Slides = [.. course.Slides.Select(slide => new SlideViewModel
            {
                Id = slide.Id,
                Title = slide.Title,
                Html = SlideRenderer.Render(slide.Html, path => files.TryGetValue(path, out var id) ? assetUrl(id) : null).Html,
                PlannedMinutes = slide.Minutes,
                Notes = [.. SlideNotes.Split(slide.Notes, references).Select(part => part.ToNotePartViewModel(files))]
            })]
        };
    }

    public static MaterialsCoursesViewModel ToMaterialsCoursesViewModel(this CourseDto course)
    {
        var files = course.Files.Where(x => CourseFormat.IsDocument(x.CoursePath)).ToList();
        return new MaterialsCoursesViewModel
        {
            Folders = [.. CourseFormat.FoldersIn(files.Select(x => x.CoursePath), course.Folders)],
            Files = [.. files.Select(x => new MaterialFileViewModel
            {
                Id = x.Id,
                Path = x.CoursePath,
                SizeBytes = x.SizeBytes,
                Size = x.SizeBytes.ToFileSize(),
                ChangedAt = DateTime.SpecifyKind(x.CorrectedAt ?? x.CreatedAt, DateTimeKind.Utc),
                IsDocument = CourseFormat.IsMarkdown(x.CoursePath)
            })]
        };
    }

    /// <param name="file">Dokumentet.</param>
    /// <param name="course">Kurset, som det hører til.</param>
    /// <param name="text">Dokumentets Markdown.</param>
    /// <param name="canEdit">Om teksten skal med, så den kan rettes.</param>
    /// <param name="assetUrl">Adressen på et billede i assets/.</param>
    /// <param name="downloadUrl">Adressen, hvor en anden fil hentes.</param>
    public static DocumentCoursesViewModel ToDocumentCoursesViewModel(this CourseFileDto file, CourseDto course, string text, bool canEdit,
        Func<Guid, string?> assetUrl, Func<Guid, string?> downloadUrl)
    {
        var files = course.Files.ToDictionary(x => x.CoursePath, x => x.Id);
        return new DocumentCoursesViewModel
        {
            Id = file.Id,
            FileName = file.OriginalFileName,
            Html = MarkdownRenderer.ToHtml(text, link => MarkdownDocument.Resolve(file.CoursePath, link, files.ContainsKey) is not { } path ? null : new MarkdownLink
            {
                Url = (CourseFormat.KindOf(path) == CourseFileKind.Asset && CourseFormat.IsMedia(path) ? assetUrl(files[path]) : downloadUrl(files[path])) ?? string.Empty,
                DocumentId = CourseFormat.IsDocument(path) && CourseFormat.IsMarkdown(path) ? files[path] : null
            }),
            Text = canEdit ? text : null,
            Version = file.ContentVersion
        };
    }

    private static NotePartViewModel ToNotePartViewModel(this SlideNotePart part, Dictionary<string, Guid> files) => new()
    {
        Text = part.Text,
        Url = part.Url,
        FileId = part.FilePath is null ? null : files[part.FilePath],
        IsDocument = part.FilePath is not null && CourseFormat.IsMarkdown(part.FilePath),
        FolderPath = part.FolderPath
    };
}
