namespace web.Managers.CourseSlides.Dtos;

public enum CourseSlidesResult
{
    Success,

    /// <summary>Kurset eller slidet findes ikke.</summary>
    NotFound,

    /// <summary>En anden har ændret kursets slides i mellemtiden.</summary>
    Changed,

    /// <summary>Filen er ikke et billede eller en video, eller den er ødelagt.</summary>
    InvalidFile,
    TooLarge,
    TooManyFiles
}
