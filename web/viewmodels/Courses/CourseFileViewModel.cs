namespace web.ViewModels.Courses;

public class CourseFileViewModel
{
    public Guid Id { get; set; }

    /// <summary>Hvad filen er, fx Kursistmateriale.</summary>
    public string Label { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;
    public string Size { get; set; } = string.Empty;

    /// <summary>Hvornår dokumentet blev rettet eller tilføjet på kursussiden. Null, når det kommer fra kursets ZIP.</summary>
    public DateTime? CorrectedAt { get; set; }

    public bool CanDelete { get; set; }
}
