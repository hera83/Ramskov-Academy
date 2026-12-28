using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses.Dtos;

/// <summary>Et dokument i kursister/ eller underviser/ og det kursus, det hører til.</summary>
public class CourseDocumentDto
{
    public string CourseSlug { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public CourseFileDto File { get; set; } = new();
    public bool CanDelete { get; set; }

    /// <summary>Numrene på de slides, hvor dokumentet er nævnt på slidet eller i noten.</summary>
    public List<int> MentionedOnSlides { get; set; } = [];
}
