namespace web.ViewModels.Courses;

/// <summary>Et stykke af en note: et weblink, en af kursets filer, en øvelsesmappe eller almindelig tekst.</summary>
public class NotePartViewModel
{
    public string Text { get; set; } = string.Empty;
    public string? Url { get; set; }
    public Guid? FileId { get; set; }
    public string? FolderName { get; set; }
}
