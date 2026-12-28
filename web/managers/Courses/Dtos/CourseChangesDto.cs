namespace web.Managers.Courses.Dtos;

public class CourseChangesDto
{
    public List<string> Added { get; set; } = [];
    public List<string> Changed { get; set; } = [];
    public List<string> Removed { get; set; } = [];
    public bool IsEmpty => Added.Count + Changed.Count + Removed.Count == 0;
}
