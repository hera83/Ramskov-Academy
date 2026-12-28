namespace web.ViewModels.Courses;

public class SlideViewModel
{
    public string Title { get; set; } = string.Empty;

    /// <summary>Renset HTML fra SlideRenderer. Må sættes direkte ind på siden.</summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>Minutterne fra notens linje "Tid: N min.", eller null, når linjen mangler.</summary>
    public double? PlannedMinutes { get; set; }

    public List<NotePartViewModel> Notes { get; set; } = [];
}
