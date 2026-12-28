namespace web.Managers.Courses.Dtos;

public class PendingCourseDetailsDto
{
    public PendingCourseDto Pending { get; set; } = new();

    /// <summary>Hvad en erstatning ændrer. Null, når kurset er nyt eller har fejl.</summary>
    public CourseChangesDto? Changes { get; set; }
}
