namespace web.Infrastructure.Slides;

/// <summary>Et stykke af en note. Højst én af Url, FilePath og FolderPath er sat. Ellers er det almindelig tekst.</summary>
public class SlideNotePart
{
    public string Text { get; set; } = string.Empty;
    public string? Url { get; set; }
    public string? FilePath { get; set; }
    public string? FolderPath { get; set; }
}
