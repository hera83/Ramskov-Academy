namespace web.ViewModels.Courses;

/// <summary>Et stykke af en note: et weblink, en af kursets filer, en mappe eller almindelig tekst.</summary>
public class NotePartViewModel
{
    public string Text { get; set; } = string.Empty;
    public string? Url { get; set; }
    public Guid? FileId { get; set; }
    /// <summary>Filen er Markdown og kan læses på siden.</summary>
    public bool IsDocument { get; set; }

    public string? FolderPath { get; set; }
}
