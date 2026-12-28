namespace web.Data.Models;

public class CourseSlide : EntityBase
{
    public Guid CourseId { get; set; }

    /// <summary>1, 2, 3 … i den rækkefølge, slides vises.</summary>
    public int Number { get; set; }

    /// <summary>Slidets sti i kurset, fx slides/01.html.</summary>
    public string FilePath { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    /// <summary>Den oprindelige HTML fra kurset. Renses, hver gang den vises (SlideRenderer).</summary>
    public string Html { get; set; } = string.Empty;

    public string Notes { get; set; } = string.Empty;

    /// <summary>Den planlagte tid. Null, når slidet ikke har en.</summary>
    public double? Minutes { get; set; }
}
