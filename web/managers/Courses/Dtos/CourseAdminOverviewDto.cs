using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses.Dtos;

public class CourseAdminOverviewDto
{
    public List<PendingCourseDto> Pending { get; set; } = [];
    public List<CourseListItemDto> Courses { get; set; } = [];
}
