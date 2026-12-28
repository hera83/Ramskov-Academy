using web.Infrastructure.Slides;

namespace web.Repositories.Courses.Dtos;

public class CourseFileDto
{
    public Guid Id { get; set; }
    public string CoursePath { get; set; } = string.Empty;

    /// <summary>Null for en fil i en mappe fra et ældre format.</summary>
    public CourseFileKind? Kind => CourseFormat.KindOf(CoursePath);

    public string OriginalFileName { get; set; } = string.Empty;
    public string RelativePath { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    /// <summary>En ny værdi, hver gang indholdet er skiftet ud. Så opdages det, når to retter samme dokument.</summary>
    public string ContentVersion => Path.GetFileNameWithoutExtension(RelativePath);

    public DateTime CreatedAt { get; set; }

    /// <summary>Hvornår dokumentet sidst blev uploadet på kursussiden. Null, når det kommer fra kursets ZIP.</summary>
    public DateTime? CorrectedAt { get; set; }
}
