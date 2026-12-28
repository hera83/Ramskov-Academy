namespace web.Managers.CourseSlides.Dtos;

/// <summary>Udfaldet af at lægge et billede eller en video i kurset.</summary>
public class AddedAssetDto
{
    public CourseSlidesResult Result { get; set; }
    public Guid FileId { get; set; }

    /// <summary>Stien i kurset, fx assets/hund.png.</summary>
    public string Path { get; set; } = string.Empty;
}
