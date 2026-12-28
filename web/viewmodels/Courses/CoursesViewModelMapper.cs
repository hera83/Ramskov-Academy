using web.Data.Models;
using web.Extensions;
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
            Slides = [.. course.Slides.Select(slide => new SlideViewModel
            {
                Title = slide.Title,
                Html = SlideRenderer.Render(slide.Html, path => files.TryGetValue(path, out var id) ? assetUrl(id) : null).Html,
                PlannedMinutes = SlideNotes.PlannedMinutes(slide.Notes),
                Notes = [.. SlideNotes.Split(slide.Notes, references).Select(part => part.ToNotePartViewModel(files))]
            })],
            Materials = course.ToCourseMaterialsViewModel()
        };
    }

    private static CourseMaterialsViewModel ToCourseMaterialsViewModel(this CourseDto course)
    {
        var files = course.Files.OrderBy(x => x.CoursePath, StringComparer.Ordinal).ToList();
        return new CourseMaterialsViewModel
        {
            Slug = course.Slug,
            StudentFiles =
            [
                .. files.Where(x => x.CoursePath == CourseFormat.StudentMaterial).Select(x => x.ToCourseFileViewModel("Kursistmateriale")),
                .. files.Where(x => x.Kind == CourseFileKind.Exercise).Select(x => x.ToCourseFileViewModel("Øvelsesark"))
            ],
            ExerciseFolders = [.. files.Where(x => x.Kind == CourseFileKind.ExerciseFile)
                .GroupBy(x => CourseFormat.ExerciseFolderOf(x.CoursePath)!)
                .Select(folder => new CourseFolderViewModel
                {
                    Name = FolderName(folder.Key),
                    Size = folder.Sum(x => x.SizeBytes).ToFileSize(),
                    Files = [.. folder.Select(x => x.ToCourseFileViewModel("Arbejdsfil", x.CoursePath[(folder.Key.Length + 1)..]))]
                })],
            InstructorFiles = [.. files.Where(x => x.CoursePath == CourseFormat.InstructorGuide).Select(x => x.ToCourseFileViewModel("Instruktørguide"))],
            OtherFiles = [.. files.Where(x => x.Kind == CourseFileKind.Material && x.CoursePath is not (CourseFormat.StudentMaterial or CourseFormat.InstructorGuide))
                .Select(x => x.ToCourseFileViewModel("Dokument"))]
        };
    }

    private static CourseFileViewModel ToCourseFileViewModel(this CourseFileDto file, string label, string? fileName = null) => new()
    {
        Id = file.Id,
        Label = label,
        FileName = fileName ?? file.OriginalFileName,
        Size = file.SizeBytes.ToFileSize(),
        CorrectedAt = file.CorrectedAt,
        CanDelete = CourseFormat.CanDelete(file.CoursePath)
    };

    private static NotePartViewModel ToNotePartViewModel(this SlideNotePart part, Dictionary<string, Guid> files) => new()
    {
        Text = part.Text,
        Url = part.Url,
        FileId = part.FilePath is null ? null : files[part.FilePath],
        FolderName = part.FolderPath is null ? null : FolderName(part.FolderPath)
    };

    private static string FolderName(string folderPath) => folderPath[CourseFormat.ExerciseFolder.Length..];
}
