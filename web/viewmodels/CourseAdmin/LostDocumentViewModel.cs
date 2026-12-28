namespace web.ViewModels.CourseAdmin;

/// <summary>Et dokument, der er rettet eller tilføjet på kursussiden, og som erstatningen fjerner.</summary>
public class LostDocumentViewModel
{
    public Guid Id { get; set; }
    public string Path { get; set; } = string.Empty;
    public DateTime CorrectedAt { get; set; }
}
