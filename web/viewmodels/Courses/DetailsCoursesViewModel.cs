namespace web.ViewModels.Courses;

public class DetailsCoursesViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }

    /// <summary>Den udgave af slidene, siden viser. Sendes med, når noget bliver rettet.</summary>
    public Guid SlidesVersion { get; set; }

    public List<SlideViewModel> Slides { get; set; } = [];
}
