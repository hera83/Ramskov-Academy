using web.Managers.Courses.Dtos;
using web.Managers.CourseSlides.Dtos;

namespace web.Managers.CourseSlides.Interfaces;

public interface ICourseSlideManager
{
    Task<ChangedSlidesDto> SaveNotesAsync(string slug, Guid slideId, string notes, Guid version, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedSlidesDto> SaveMinutesAsync(string slug, Guid slideId, double? minutes, Guid version, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedSlidesDto> SaveDurationAsync(string slug, int durationMinutes, Guid version, Guid? userId, CancellationToken cancellationToken = default);
    Task<ChangedSlidesDto> SaveAllAsync(string slug, IReadOnlyList<EditSlideDto> slides, Guid version, Guid? userId, CancellationToken cancellationToken = default);
    Task<AddedAssetDto> AddAssetAsync(string slug, CourseUploadDto upload, Guid? userId, CancellationToken cancellationToken = default);
}
