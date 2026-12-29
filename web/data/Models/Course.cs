namespace web.Data.Models;

public class Course : EntityBase
{
    /// <summary>Kursets ID fra course.json = kursusmappens navn. Ændres aldrig.</summary>
    public string Slug { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    /// <summary>Forsidens sti i kurset, fx assets/cover.jpg.</summary>
    public string? CoverPath { get; set; }

    /// <summary>Den udgave af kursusformatet, slides og filer er gemt i (CourseFormat.CurrentVersion). Lavere: kurset bliver opgraderet, når appen starter.</summary>
    public int FormatVersion { get; set; }

    /// <summary>Får en ny værdi, hver gang kursets slides, noter eller tider ændres. Så kan to, der retter samtidig, ikke overskrive hinanden.</summary>
    public Guid SlidesVersion { get; set; }

    /// <summary>Hvornår slides, noter eller tider sidst blev rettet på kursussiden. Null, når de er som i kursets ZIP.</summary>
    public DateTime? SlidesCorrectedAt { get; set; }

    /// <summary>Hvornår titel, beskrivelse, kategori, varighed eller billede sidst blev rettet på kursusoversigten. Null, når de er som i kursets ZIP.</summary>
    public DateTime? DetailsCorrectedAt { get; set; }

    /// <summary>Mapper, der er oprettet på kursussiden, fx kursister/billeder. Så findes en mappe også, når den er tom.</summary>
    public List<string> Folders { get; set; } = [];

    public List<CourseSlide> Slides { get; set; } = [];
    public List<CourseFile> Files { get; set; } = [];
}
