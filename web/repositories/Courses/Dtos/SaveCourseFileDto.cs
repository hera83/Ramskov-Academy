namespace web.Repositories.Courses.Dtos;

public class SaveCourseFileDto
{
    /// <summary>Stien i kursusmappen, fx assets/cover.jpg.</summary>
    public string CoursePath { get; set; } = string.Empty;

    /// <summary>Åbner indholdet. Kaldes præcis én gang, og én fil ad gangen.</summary>
    public required Func<Stream> OpenRead { get; set; }
}
