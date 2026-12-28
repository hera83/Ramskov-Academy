using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Data.Models;
using web.Infrastructure.Files;
using web.Repositories.Courses.Dtos;
using web.Repositories.Courses.Interfaces;
using web.Repositories.Courses.Mappers;

namespace web.Repositories.Courses;

/// <summary>
/// Ejer kurset, dets slides og dets filer. Nye filer skrives først, og gamle slettes til sidst.
/// Så efterlader et afbrudt gem aldrig et kursus uden sine filer.
/// </summary>
public class CourseRepository(WebDbContext dbContext, AppFileStore fileStore) : ICourseRepository
{
    private const string Folder = "Courses";

    public Task<List<CourseListItemDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.Courses.AsNoTracking()
            .OrderBy(x => x.Slug)
            .Select(CourseMapper.ToListItemExpression)
            .ToListAsync(cancellationToken);

    public async Task<CourseDto?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses.AsNoTracking().FirstOrDefaultAsync(x => x.Slug == slug, cancellationToken);
        if (course is null)
        {
            return null;
        }

        var slides = await dbContext.CourseSlides.AsNoTracking()
            .Where(x => x.CourseId == course.Id)
            .OrderBy(x => x.Number)
            .Select(CourseMapper.ToSlideDtoExpression)
            .ToListAsync(cancellationToken);
        var files = await dbContext.CourseFiles.AsNoTracking()
            .Where(x => x.CourseId == course.Id)
            .OrderBy(x => x.CoursePath)
            .Select(CourseMapper.ToFileDtoExpression)
            .ToListAsync(cancellationToken);
        return course.ToDto(slides, files);
    }

    public Task<CourseFileDto?> GetFileAsync(Guid fileId, CancellationToken cancellationToken = default) =>
        dbContext.CourseFiles.AsNoTracking()
            .Where(x => x.Id == fileId)
            .Select(CourseMapper.ToFileDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public string GetAbsolutePath(CourseFileDto file) => fileStore.AbsolutePath(file.RelativePath);

    public Stream OpenRead(CourseFileDto file) => fileStore.OpenRead(file.RelativePath);

    public async Task<bool> CreateAsync(SaveCourseDto dto, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Courses.AnyAsync(x => x.Slug == dto.Slug, cancellationToken))
        {
            return false;
        }

        var course = new Course { Slug = dto.Slug };
        dto.ApplyTo(course);
        await SaveAsync(dto, course, isNew: true, cancellationToken);
        return true;
    }

    public async Task<bool> ReplaceAsync(SaveCourseDto dto, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses.FirstOrDefaultAsync(x => x.Slug == dto.Slug, cancellationToken);
        if (course is null)
        {
            return false;
        }

        dto.ApplyTo(course);
        await SaveAsync(dto, course, isNew: false, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(string slug, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var oldFiles = await dbContext.CourseFiles
            .Where(x => dbContext.Courses.Any(c => c.Id == x.CourseId && c.Slug == slug))
            .Select(x => x.RelativePath)
            .ToListAsync(cancellationToken);
        if (await dbContext.Courses.Where(x => x.Slug == slug).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return false;
        }

        await transaction.CommitAsync(cancellationToken);
        fileStore.Delete(oldFiles);
        return true;
    }

    public async Task<int> DeleteOrphanFilesAsync(CancellationToken cancellationToken = default)
    {
        var known = await dbContext.CourseFiles.Select(x => x.RelativePath).ToHashSetAsync(cancellationToken);
        return fileStore.DeleteOrphans(Folder, known);
    }

    private async Task SaveAsync(SaveCourseDto dto, Course course, bool isNew, CancellationToken cancellationToken)
    {
        List<string> newFiles = [];
        List<string> oldFiles = [];
        try
        {
            List<CourseFile> files = [];
            foreach (var file in dto.Files)
            {
                files.Add(await WriteFileAsync(file, course.Id, newFiles, cancellationToken));
            }

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            if (isNew)
            {
                dbContext.Courses.Add(course);
            }
            else
            {
                oldFiles = await dbContext.CourseFiles.Where(x => x.CourseId == course.Id).Select(x => x.RelativePath).ToListAsync(cancellationToken);
                await dbContext.CourseSlides.Where(x => x.CourseId == course.Id).ExecuteDeleteAsync(cancellationToken);
                await dbContext.CourseFiles.Where(x => x.CourseId == course.Id).ExecuteDeleteAsync(cancellationToken);
                // UpdatedAt skal også ændres, når kun slides eller filer er nye.
                dbContext.Entry(course).State = EntityState.Modified;
            }

            dbContext.CourseSlides.AddRange(dto.Slides.Select(x => x.ToEntity(course.Id)));
            dbContext.CourseFiles.AddRange(files);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            dbContext.ChangeTracker.Clear();
            fileStore.Delete(newFiles);
            throw;
        }

        fileStore.Delete(oldFiles);
    }

    private async Task<CourseFile> WriteFileAsync(SaveCourseFileDto file, Guid courseId, List<string> written, CancellationToken cancellationToken)
    {
        var relativePath = AppFileStore.NewPath(Folder, Path.GetExtension(file.CoursePath));
        written.Add(relativePath);
        var size = await fileStore.WriteAsync(relativePath, async (target, token) =>
        {
            await using var source = file.OpenRead();
            await source.CopyToAsync(target, token);
        }, cancellationToken);
        return CourseMapper.ToFileEntity(file.CoursePath, courseId, relativePath, size);
    }
}
