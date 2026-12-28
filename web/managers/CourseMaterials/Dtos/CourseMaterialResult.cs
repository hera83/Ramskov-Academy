namespace web.Managers.CourseMaterials.Dtos;

public enum CourseMaterialResult
{
    Success,

    /// <summary>Kurset, filen eller mappen findes ikke.</summary>
    NotFound,

    /// <summary>En anden har ændret kurset eller dokumentet i mellemtiden.</summary>
    Changed,

    /// <summary>Filen er tom.</summary>
    Empty,
    TooLarge,

    /// <summary>Filen er en anden type end den, den skal erstatte eller have navn efter.</summary>
    DifferentType,

    /// <summary>Indholdet er ødelagt eller passer ikke til filtypen.</summary>
    Invalid,

    /// <summary>Navnet kan ikke bruges, eller stien bliver for lang.</summary>
    InvalidName,
    AlreadyExists,
    TooManyFiles,

    /// <summary>En mappe kan ikke flyttes ind i sig selv.</summary>
    IntoItself
}
