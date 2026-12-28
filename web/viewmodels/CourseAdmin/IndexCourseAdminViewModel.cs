namespace web.ViewModels.CourseAdmin;

public class IndexCourseAdminViewModel
{
    public List<StatusMessageViewModel> Messages { get; set; } = [];
    public List<PendingCourseViewModel> Pending { get; set; } = [];
    public List<CourseAdminListItemViewModel> Courses { get; set; } = [];
    public string TotalSize { get; set; } = string.Empty;
    public long MaxUploadBytes { get; set; }
    public string MaxUploadSize { get; set; } = string.Empty;
    public int NewCount { get; set; }
    public int NewWithWarningsCount { get; set; }
}
