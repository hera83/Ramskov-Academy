using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses.Dtos;

public class CourseChangesDto
{
    public List<string> Added { get; set; } = [];
    public List<string> Changed { get; set; } = [];
    public List<string> Removed { get; set; } = [];

    /// <summary>Dokumenter, der er rettet eller tilføjet på kursussiden, og som uploaden mangler eller har en anden udgave af.</summary>
    public List<CourseFileDto> LostDocuments { get; set; } = [];

    /// <summary>Hvornår slides, noter eller tider sidst blev rettet på kursussiden, når uploaden har andre. Ellers null.</summary>
    public DateTime? LostSlidesCorrectedAt { get; set; }

    public bool IsEmpty => Added.Count + Changed.Count + Removed.Count == 0;
}
