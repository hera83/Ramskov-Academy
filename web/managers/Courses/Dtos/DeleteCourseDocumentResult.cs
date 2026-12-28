namespace web.Managers.Courses.Dtos;

public enum DeleteCourseDocumentResult
{
    Success,
    NotFound,

    /// <summary>Formatet kræver dokumentet, eller det ligger i en øvelsesmappe.</summary>
    NotAllowed
}
