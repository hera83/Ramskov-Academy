namespace web.Managers.Courses.Dtos;

public enum SaveCourseDocumentResult
{
    Success,
    NotFound,

    /// <summary>Filen er tom.</summary>
    Empty,
    TooLarge,

    /// <summary>Filtypen kan ikke uploades som et nyt dokument.</summary>
    TypeNotAllowed,

    /// <summary>Filen er en anden type end den, den skal erstatte.</summary>
    DifferentType,

    /// <summary>Indholdet er ødelagt eller passer ikke til filtypen.</summary>
    Invalid,

    /// <summary>Navnet har ingen bogstaver eller tal, der kan bruges.</summary>
    InvalidName,
    AlreadyExists,
    TooManyFiles
}
