using web.Repositories.Courses.Dtos;

namespace web.ViewModels.Courses;

public static class CoursesViewModelMapper
{
    public static DetailsCoursesViewModel ToDetailsCoursesViewModel(this CourseDto course) => new()
    {
        Slug = course.Slug,
        Title = course.Title,
        Description = course.Description,
        Category = course.Category,
        DurationMinutes = course.DurationMinutes,
        SlideCount = course.Slides.Count
    };
}
