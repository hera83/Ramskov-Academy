namespace web.ViewModels.CourseAdmin;

public class CourseChangesViewModel
{
    public List<string> Added { get; set; } = [];
    public List<string> Changed { get; set; } = [];
    public List<string> Removed { get; set; } = [];
    public List<LostDocumentViewModel> LostDocuments { get; set; } = [];
    public DateTime? LostSlidesCorrectedAt { get; set; }
    public DateTime? LostDetailsCorrectedAt { get; set; }
    public bool HasLost => LostDocuments.Count > 0 || LostSlidesCorrectedAt is not null || LostDetailsCorrectedAt is not null;
    public bool IsEmpty => Added.Count + Changed.Count + Removed.Count == 0;
}
