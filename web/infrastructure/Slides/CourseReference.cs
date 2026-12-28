namespace web.Infrastructure.Slides;

/// <summary>En henvisning i en tekst. Er både FilePath og FolderPath null, peger den på noget, der ikke findes.</summary>
public class CourseReference
{
    public int Index { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? FilePath { get; set; }
    public string? FolderPath { get; set; }
    public bool IsMissing => FilePath is null && FolderPath is null;
}
