namespace web.Managers.CourseSlides.Dtos;

public enum CourseSlidesResult
{
    Success,

    /// <summary>Kurset eller slidet findes ikke.</summary>
    NotFound,

    /// <summary>En anden har ændret kursets slides i mellemtiden.</summary>
    Changed
}
