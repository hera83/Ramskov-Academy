namespace web.Data.Models;

public class CourseFile : EntityBase
{
    public Guid CourseId { get; set; }

    /// <summary>Stien i kursusmappen, fx oevelser/01-moedet.docx.</summary>
    public string CoursePath { get; set; } = string.Empty;

    public CourseFileKind Kind { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Stien på disken, relativt til app_files/.</summary>
    public string RelativePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Hvornår dokumentet sidst blev uploadet på kursussiden. Null, når det kommer fra kursets ZIP.</summary>
    public DateTime? CorrectedAt { get; set; }
}
