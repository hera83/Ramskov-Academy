namespace web.Managers.CourseSlides.Dtos;

/// <summary>Et slide fra editoren.</summary>
public class EditSlideDto
{
    /// <summary>Null for et nyt slide.</summary>
    public Guid? Id { get; set; }

    public string Title { get; set; } = string.Empty;

    /// <summary>Null, når indholdet ikke er ændret. Et nyt slide har altid indhold.</summary>
    public string? Html { get; set; }

    /// <summary>Kun til et nyt slide. Ellers beholder slidet sin note.</summary>
    public string Notes { get; set; } = string.Empty;

    /// <summary>Kun til et nyt slide. Ellers beholder slidet sin tid.</summary>
    public double? Minutes { get; set; }
}
