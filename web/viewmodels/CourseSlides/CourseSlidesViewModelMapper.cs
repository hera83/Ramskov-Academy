using web.Infrastructure.Slides;
using web.Managers.CourseSlides.Dtos;
using web.Repositories.Courses.Dtos;

namespace web.ViewModels.CourseSlides;

public static class CourseSlidesViewModelMapper
{
    public static ChangeCourseSlidesViewModel ToChangeCourseSlidesViewModel(this ChangedSlidesDto change) => new() { Version = change.Version };

    public static List<EditSlideDto> ToEditSlideDtos(this SaveCourseSlidesViewModel model) => [.. model.Slides.Select(x => new EditSlideDto
    {
        Id = x.Id,
        Title = x.Title,
        // Et nyt slide har altid indhold, også når det er tomt.
        Html = x.Id is null ? x.Html ?? string.Empty : x.Html,
        Notes = x.Notes ?? string.Empty,
        Minutes = x.Minutes
    })];

    /// <param name="course">Kurset.</param>
    /// <param name="assetUrl">Adressen, hvor filen vises.</param>
    public static List<AssetCourseSlidesViewModel> ToAssetCourseSlidesViewModels(this CourseDto course, Func<Guid, string?> assetUrl) =>
        [.. course.Files.Where(x => CourseFormat.KindOf(x.CoursePath) == CourseFileKind.Asset && CourseFormat.IsMedia(x.CoursePath))
            .Select(x => ToAssetCourseSlidesViewModel(x.CoursePath, assetUrl(x.Id)))];

    public static AssetCourseSlidesViewModel ToAssetCourseSlidesViewModel(string path, string? url) =>
        new() { Path = path, Url = url ?? string.Empty, IsVideo = CourseFormat.IsVideo(path) };
}
