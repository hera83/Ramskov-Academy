using web.Managers.CourseSlides.Dtos;

namespace web.ViewModels.CourseSlides;

public static class CourseSlidesViewModelMapper
{
    public static ChangeCourseSlidesViewModel ToChangeCourseSlidesViewModel(this ChangedSlidesDto change) => new() { Version = change.Version };
}
