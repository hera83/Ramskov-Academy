namespace web.ViewModels.Courses;

public class SlideViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;

    /// <summary>Renset HTML fra SlideRenderer. Må sættes direkte ind på siden.</summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>Den planlagte tid, eller null, når slidet ikke har en.</summary>
    public double? PlannedMinutes { get; set; }

    public List<NotePartViewModel> Notes { get; set; } = [];
}
