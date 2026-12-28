namespace web.Managers.Courses.Dtos;

public enum ImportCourseResult
{
    Success,

    /// <summary>Uploaden er væk: importeret, kasseret, udløbet eller afløst af en nyere.</summary>
    NotFound,

    /// <summary>Kurset har fejl.</summary>
    HasErrors,

    /// <summary>Et nyt kursus findes nu i forvejen. En erstatning skal godkendes særskilt.</summary>
    AlreadyExists,

    /// <summary>Kurset, der skulle erstattes, findes ikke længere.</summary>
    CourseMissing
}
