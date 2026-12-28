namespace web.ViewModels.CourseAdmin;

public class StatusMessageViewModel
{
    /// <summary>good, warn eller error (klasserne i site.css).</summary>
    public string Kind { get; set; } = "good";

    public string Text { get; set; } = string.Empty;
}
