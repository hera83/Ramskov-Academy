namespace web.Repositories.Courses.Dtos;

public class SaveCourseFileDto
{
    /// <summary>Stien i kursusmappen, fx assets/cover.jpg.</summary>
    public string CoursePath { get; set; } = string.Empty;

    /// <summary>Åbner indholdet. Det skal kunne åbnes flere gange.</summary>
    public required Func<Stream> OpenRead { get; set; }

    /// <summary>Hvornår dokumentet sidst blev rettet på kursussiden, eller null.</summary>
    public DateTime? CorrectedAt { get; set; }
}
