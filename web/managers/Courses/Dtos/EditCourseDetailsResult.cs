namespace web.Managers.Courses.Dtos;

public enum EditCourseDetailsResult
{
    Success,
    NotFound,

    /// <summary>En anden har ændret oplysningerne i mellemtiden.</summary>
    Changed,

    /// <summary>Billedet er ødelagt, af en forkert type eller findes ikke i kurset.</summary>
    InvalidImage,
    TooLarge,
    TooManyFiles
}
