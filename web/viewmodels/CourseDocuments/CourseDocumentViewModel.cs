namespace web.ViewModels.CourseDocuments;

/// <summary>Et dokument i et kursus, som det er lige nu.</summary>
public class CourseDocumentViewModel
{
    public Guid Id { get; set; }
    public string CourseSlug { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;

    /// <summary>Filtypen med punktum, fx .docx.</summary>
    public string Extension { get; set; } = string.Empty;

    public string Size { get; set; } = string.Empty;

    /// <summary>Hvornår dokumentet kom ind i Academy eller sidst blev rettet.</summary>
    public DateTime ChangedAt { get; set; }

    /// <summary>De slides, der nævner dokumentet, fx "slide 3 og 7". Tom, når ingen gør.</summary>
    public string MentionedOn { get; set; } = string.Empty;
}
