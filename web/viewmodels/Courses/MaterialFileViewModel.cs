namespace web.ViewModels.Courses;

public class MaterialFileViewModel
{
    public Guid Id { get; set; }

    /// <summary>Stien i kurset, fx kursister/kursistmateriale.md.</summary>
    public string Path { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
    public string Size { get; set; } = string.Empty;

    /// <summary>Hvornår filen kom ind i Academy eller sidst blev rettet (UTC).</summary>
    public DateTime ChangedAt { get; set; }

    /// <summary>Filen er Markdown og kan læses på siden.</summary>
    public bool IsDocument { get; set; }
}
