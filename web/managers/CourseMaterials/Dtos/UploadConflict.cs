namespace web.Managers.CourseMaterials.Dtos;

/// <summary>Hvad der skal ske, når mappen allerede har en fil med samme navn.</summary>
public enum UploadConflict
{
    /// <summary>Afvis uploaden, så brugeren kan vælge.</summary>
    Ask,
    Replace,

    /// <summary>Behold begge. Den nye får et tal efter navnet.</summary>
    KeepBoth
}
