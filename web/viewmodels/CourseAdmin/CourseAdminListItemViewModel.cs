namespace web.ViewModels.CourseAdmin;

public class CourseAdminListItemViewModel
{
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int SlideCount { get; set; }
    public string Size { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
