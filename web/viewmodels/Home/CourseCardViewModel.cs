namespace web.ViewModels.Home;

public class CourseCardViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public int SlideCount { get; set; }

    /// <summary>Forsidebilledet, eller null, når Initials vises i stedet.</summary>
    public Guid? CoverFileId { get; set; }

    /// <summary>Kursets forbogstaver, fx AIB.</summary>
    public string Initials { get; set; } = string.Empty;

    /// <summary>Baggrunden bag forbogstaverne: 0, 1 eller 2.</summary>
    public int Tone { get; set; }
}
