namespace web.Managers.CourseMaterials.Dtos;

/// <summary>Udfaldet af en ændring i kursets materialer.</summary>
public class ChangedMaterialDto
{
    public CourseMaterialResult Result { get; set; }

    /// <summary>Filen eller mappen, som den hedder bagefter. Ved AlreadyExists den, der har navnet i forvejen.</summary>
    public string Path { get; set; } = string.Empty;

    /// <summary>Et Word-dokument blev lavet om til Markdown.</summary>
    public bool IsConverted { get; set; }
}
