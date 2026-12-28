namespace web.ViewModels.CourseSlides;

/// <summary>Et billede eller en video, der kan sættes ind på et slide.</summary>
public class AssetCourseSlidesViewModel
{
    /// <summary>Stien i kurset, fx assets/hund.png.</summary>
    public string Path { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public bool IsVideo { get; set; }
}
