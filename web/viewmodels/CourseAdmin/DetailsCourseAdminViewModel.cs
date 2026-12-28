namespace web.ViewModels.CourseAdmin;

public class DetailsCourseAdminViewModel
{
    public PendingCourseViewModel Course { get; set; } = new();
    public List<string> Errors { get; set; } = [];
    public List<string> Warnings { get; set; } = [];
    public string Category { get; set; } = string.Empty;
    public bool IsNewCategory { get; set; }
    public int DurationMinutes { get; set; }

    /// <summary>Kursets varighed minus slidernes tider.</summary>
    public double PlannedBreakMinutes { get; set; }

    public int SlideCount { get; set; }
    public int AssetCount { get; set; }
    public int MaterialCount { get; set; }
    public int ExerciseCount { get; set; }
    public int ExerciseFileCount { get; set; }

    /// <summary>Null, når kurset er nyt eller har fejl.</summary>
    public CourseChangesViewModel? Changes { get; set; }
}
