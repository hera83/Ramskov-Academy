using System.Linq.Expressions;
using System.Security.Cryptography;
using System.Text.Json;
using web.Data.Models;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Dtos;

namespace web.Repositories.Courses.Mappers;

public static class CourseMapper
{
    public static readonly Expression<Func<Course, CourseListItemDto>> ToListItemExpression = x => new CourseListItemDto
    {
        Id = x.Id,
        Slug = x.Slug,
        Title = x.Title,
        Description = x.Description,
        Category = x.Category,
        DurationMinutes = x.DurationMinutes,
        FormatVersion = x.FormatVersion,
        CoverFileId = x.Files.Where(f => f.CoursePath == x.CoverPath).Select(f => (Guid?)f.Id).FirstOrDefault(),
        SlideCount = x.Slides.Count,
        SizeBytes = x.Files.Sum(f => f.SizeBytes),
        UpdatedAt = x.UpdatedAt
    };

    public static readonly Expression<Func<CourseFile, CourseFileDto>> ToFileDtoExpression = x => new CourseFileDto
    {
        Id = x.Id,
        CoursePath = x.CoursePath,
        OriginalFileName = x.OriginalFileName,
        RelativePath = x.RelativePath,
        ContentType = x.ContentType,
        SizeBytes = x.SizeBytes,
        CreatedAt = x.CreatedAt,
        CorrectedAt = x.CorrectedAt
    };

    private static readonly Func<CourseFile, CourseFileDto> CompiledToFileDto = ToFileDtoExpression.Compile();

    public static readonly Expression<Func<CourseSlide, CourseSlideDto>> ToSlideDtoExpression = x => new CourseSlideDto
    {
        Id = x.Id,
        Number = x.Number,
        FilePath = x.FilePath,
        Title = x.Title,
        Html = x.Html,
        Notes = x.Notes,
        Minutes = x.Minutes
    };

    public static CourseFileDto ToDto(this CourseFile entity) => CompiledToFileDto(entity);

    public static CourseDto ToDto(this Course entity, List<CourseSlideDto> slides, List<CourseFileDto> files) => new()
    {
        Id = entity.Id,
        Slug = entity.Slug,
        Title = entity.Title,
        Description = entity.Description,
        Category = entity.Category,
        DurationMinutes = entity.DurationMinutes,
        CoverPath = entity.CoverPath,
        FormatVersion = entity.FormatVersion,
        SlidesVersion = entity.SlidesVersion,
        SlidesCorrectedAt = entity.SlidesCorrectedAt,
        DetailsVersion = entity.DetailsVersion(),
        DetailsCorrectedAt = entity.DetailsCorrectedAt,
        Folders = [.. entity.Folders],
        Slides = slides,
        Files = files
    };

    /// <summary>Regnet ud fra felterne, så en ændring af slides eller filer ikke giver en ny udgave.</summary>
    public static string DetailsVersion(this Course entity) => Convert.ToHexStringLower(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new[] { entity.Title, entity.Description, entity.Category, entity.DurationMinutes.ToString(), entity.CoverPath })));

    public static void ApplyTo(this UpdateCourseDetailsDto dto, Course entity)
    {
        entity.Title = dto.Title;
        entity.Description = dto.Description;
        entity.Category = dto.Category;
        entity.DurationMinutes = dto.DurationMinutes;
        entity.CoverPath = dto.CoverPath;
    }

    /// <summary>Kursets egne felter. Slug ændres aldrig på et kursus, der findes.</summary>
    public static void ApplyTo(this SaveCourseDto dto, Course entity)
    {
        entity.Title = dto.Title;
        entity.Description = dto.Description;
        entity.Category = dto.Category;
        entity.DurationMinutes = dto.DurationMinutes;
        entity.CoverPath = dto.CoverPath;
        entity.FormatVersion = dto.FormatVersion;
        entity.SlidesVersion = Guid.NewGuid();
        entity.SlidesCorrectedAt = null;
        entity.DetailsCorrectedAt = null;
        entity.Folders = [];
    }

    public static CourseSlide ToEntity(this CourseSlideDto dto, Guid courseId)
    {
        var entity = new CourseSlide { CourseId = courseId };
        dto.ApplyTo(entity);
        return entity;
    }

    public static void ApplyTo(this CourseSlideDto dto, CourseSlide entity)
    {
        entity.Number = dto.Number;
        entity.FilePath = dto.FilePath;
        entity.Title = dto.Title;
        entity.Html = dto.Html;
        entity.Notes = dto.Notes;
        entity.Minutes = dto.Minutes;
    }

    public static CourseFile ToEntity(this SaveCourseFileDto dto, Guid courseId, string relativePath, long sizeBytes)
    {
        var entity = new CourseFile { CourseId = courseId, RelativePath = relativePath, SizeBytes = sizeBytes, CorrectedAt = dto.CorrectedAt };
        entity.MoveTo(dto.CoursePath);
        return entity;
    }

    /// <summary>Giver filen en sti i kurset og det navn og den type, der følger af den.</summary>
    public static void MoveTo(this CourseFile entity, string coursePath)
    {
        entity.CoursePath = CourseFormat.IsContent(coursePath) ? coursePath : throw new ArgumentException($"Stien {coursePath} hører ikke til i et kursus.", nameof(coursePath));
        entity.OriginalFileName = CourseFormat.NameOf(coursePath);
        entity.ContentType = CourseFormat.ContentType(coursePath);
    }
}
