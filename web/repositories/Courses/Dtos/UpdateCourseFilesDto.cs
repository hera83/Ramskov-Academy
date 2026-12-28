namespace web.Repositories.Courses.Dtos;

/// <summary>Ændringer i et kursus' filer, som gemmes samlet eller slet ikke.</summary>
public class UpdateCourseFilesDto
{
    public List<SaveCourseFileDto> Added { get; set; } = [];

    /// <summary>Nyt indhold til filer, der findes. Filen beholder sit id. Stien i SaveCourseFileDto bruges ikke.</summary>
    public Dictionary<Guid, SaveCourseFileDto> Contents { get; set; } = [];

    /// <summary>Nye stier til filer, der er omdøbt eller flyttet.</summary>
    public Dictionary<Guid, string> Paths { get; set; } = [];

    public HashSet<Guid> Deleted { get; set; } = [];

    /// <summary>De tomme mapper, kurset skal have bagefter, eller null, når de er de samme.</summary>
    public List<string>? Folders { get; set; }

    /// <summary>Slides, hvor HTML eller noter er ændret, fordi en fil har fået en ny sti.</summary>
    public List<CourseSlideDto> Slides { get; set; } = [];

    /// <summary>Den udgave af slidene, som Slides er lavet ud fra.</summary>
    public Guid SlidesVersion { get; set; }
}
