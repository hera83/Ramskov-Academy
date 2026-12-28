namespace web.Managers.Courses.Dtos;

/// <summary>Én uploadet ZIP-fil.</summary>
public class CourseUploadDto
{
    public string FileName { get; set; } = string.Empty;

    /// <summary>Åbner filen. Strømmen skal kunne spoles (CanSeek).</summary>
    public required Func<Stream> OpenRead { get; set; }
}
