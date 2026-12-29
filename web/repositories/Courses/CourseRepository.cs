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
    private const string BackupFolder = "Backups";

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

    public async Task<CourseDto?> GetByFileIdAsync(Guid fileId, CancellationToken cancellationToken = default)
    {
        var slug = await dbContext.Courses.Where(x => x.Files.Any(f => f.Id == fileId)).Select(x => x.Slug).FirstOrDefaultAsync(cancellationToken);
        return slug is null ? null : await GetBySlugAsync(slug, cancellationToken);
    }

    public string GetAbsolutePath(CourseFileDto file) => fileStore.AbsolutePath(file.RelativePath);

    public Stream OpenRead(CourseFileDto file) => fileStore.OpenRead(file.RelativePath);

    public async Task<string> ReadTextAsync(CourseFileDto file, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(OpenRead(file));
        return await reader.ReadToEndAsync(cancellationToken);
    }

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

    public async Task<bool> UpdateFilesAsync(string slug, UpdateCourseFilesDto dto, CancellationToken cancellationToken = default)
    {
        var course = await dbContext.Courses.FirstOrDefaultAsync(x => x.Slug == slug, cancellationToken);
        if (course is null || (dto.Slides.Count > 0 && course.SlidesVersion != dto.SlidesVersion))
        {
            return false;
        }

        List<string> written = [];
        List<string> oldFiles = [];
        try
        {
            var ids = dto.Contents.Keys.Concat(dto.Paths.Keys).Concat(dto.Deleted).ToHashSet();
            var files = await dbContext.CourseFiles.Where(x => x.CourseId == course.Id && ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, cancellationToken);
            if (files.Count != ids.Count)
            {
                // En anden har slettet en af filerne i mellemtiden.
                dbContext.ChangeTracker.Clear();
                return false;
            }

            foreach (var id in dto.Deleted)
            {
                oldFiles.Add(files[id].RelativePath);
                dbContext.CourseFiles.Remove(files[id]);
            }

            foreach (var (id, path) in dto.Paths)
            {
                files[id].MoveTo(path);
            }

            foreach (var (id, content) in dto.Contents)
            {
                // Rækken beholder sit id, så links til dokumentet stadig virker.
                var next = await WriteFileAsync(content, course.Id, written, cancellationToken);
                oldFiles.Add(files[id].RelativePath);
                files[id].RelativePath = next.RelativePath;
                files[id].SizeBytes = next.SizeBytes;
                files[id].CorrectedAt = content.CorrectedAt;
            }

            foreach (var file in dto.Added)
            {
                dbContext.CourseFiles.Add(await WriteFileAsync(file, course.Id, written, cancellationToken));
            }

            if (dto.Slides.Count > 0)
            {
                var slides = await dbContext.CourseSlides.Where(x => x.CourseId == course.Id).ToDictionaryAsync(x => x.Number, cancellationToken);
                foreach (var slide in dto.Slides)
                {
                    slides[slide.Number].Html = slide.Html;
                    slides[slide.Number].Notes = slide.Notes;
                }

                course.SlidesVersion = Guid.NewGuid();
            }

            course.Folders = dto.Folders ?? course.Folders;
            // UpdatedAt skal også ændres, når kun filer er nye.
            dbContext.Entry(course).State = EntityState.Modified;
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            dbContext.ChangeTracker.Clear();
            fileStore.Delete(written);
            throw;
        }

        fileStore.Delete(oldFiles);
        return true;
    }

    public async Task<Guid?> UpdateSlidesAsync(string slug, UpdateCourseSlidesDto dto, CancellationToken cancellationToken = default)
    {
        // Transaktionen har skrivelåsen fra begyndelsen, så to, der gemmer samtidig, kommer efter hinanden.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var course = await dbContext.Courses.FirstOrDefaultAsync(x => x.Slug == slug, cancellationToken);
        if (course is null || course.SlidesVersion != dto.Version)
        {
            return null;
        }

        // Numrene er unikke i kurset. De gamle flyttes af vejen, så slides kan bytte plads.
        await dbContext.CourseSlides.Where(x => x.CourseId == course.Id).ExecuteUpdateAsync(x => x.SetProperty(s => s.Number, s => -s.Number), cancellationToken);
        var existing = await dbContext.CourseSlides.Where(x => x.CourseId == course.Id).ToDictionaryAsync(x => x.Id, cancellationToken);
        var kept = dto.Slides.Select(x => x.Id).ToHashSet();
        dbContext.CourseSlides.RemoveRange(existing.Values.Where(x => !kept.Contains(x.Id)));
        foreach (var (i, slide) in dto.Slides.Index())
        {
            slide.Number = i + 1;
            if (existing.TryGetValue(slide.Id, out var entity)) slide.ApplyTo(entity);
            else dbContext.CourseSlides.Add(slide.ToEntity(course.Id));
        }

        course.DurationMinutes = dto.DurationMinutes;
        course.SlidesVersion = Guid.NewGuid();
        course.SlidesCorrectedAt = DateTime.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return course.SlidesVersion;
    }

    public async Task<bool> UpdateDetailsAsync(string slug, UpdateCourseDetailsDto dto, CancellationToken cancellationToken = default)
    {
        List<string> written = [];
        try
        {
            // Transaktionen har skrivelåsen fra begyndelsen, så to, der gemmer samtidig, kommer efter hinanden.
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var course = await dbContext.Courses.FirstOrDefaultAsync(x => x.Slug == slug, cancellationToken);
            if (course is null || course.DetailsVersion() != dto.Version)
            {
                return false;
            }

            if (dto.NewCover is not null)
            {
                dbContext.CourseFiles.Add(await WriteFileAsync(dto.NewCover, course.Id, written, cancellationToken));
            }

            // Varigheden gemmes også sammen med slides, så en åben kursusside må ikke skrive den gamle tilbage.
            if (course.DurationMinutes != dto.DurationMinutes)
            {
                course.SlidesVersion = Guid.NewGuid();
            }

            dto.ApplyTo(course);
            course.DetailsCorrectedAt = DateTime.UtcNow;
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            dbContext.ChangeTracker.Clear();
            fileStore.Delete(written);
            throw;
        }
    }

    public async Task<string> SaveBackupAsync(string name, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken = default)
    {
        var relativePath = $"{BackupFolder}/{name}-{DateTime.UtcNow:yyyyMMdd-HHmmss}.zip";
        try
        {
            await fileStore.WriteAsync(relativePath, write, cancellationToken);
        }
        catch
        {
            fileStore.Delete([relativePath]);
            throw;
        }

        return relativePath;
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
        return file.ToEntity(courseId, relativePath, size);
    }
}
