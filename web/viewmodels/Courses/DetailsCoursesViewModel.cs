namespace web.ViewModels.Courses;

public class DetailsCoursesViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public List<SlideViewModel> Slides { get; set; } = [];
    public CourseMaterialsViewModel Materials { get; set; } = new();
}
