using Microsoft.EntityFrameworkCore;
using web.Data;
using web.Infrastructure.Files;
using web.Repositories.CourseImports.Dtos;
using web.Repositories.CourseImports.Interfaces;
using web.Repositories.CourseImports.Mappers;

namespace web.Repositories.CourseImports;

public class CourseImportRepository(WebDbContext dbContext, AppFileStore files) : ICourseImportRepository
{
    private const string Folder = "CourseImports";

    public async Task<List<CourseImportDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var imports = await dbContext.CourseImports.AsNoTracking().OrderBy(x => x.Slug).ToListAsync(cancellationToken);
        return [.. imports.Select(x => x.ToDto())];
    }

    public async Task<CourseImportDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        (await dbContext.CourseImports.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken))?.ToDto();

    public Stream OpenRead(CourseImportDto import) =>
        files.OpenRead(import.RelativePath ?? throw new InvalidOperationException($"The import {import.Id} has no file."));

    public async Task CreateAsync(CreateCourseImportDto dto, CancellationToken cancellationToken = default)
    {
        string? relativePath = null;
        List<string> oldFiles;
        try
        {
            long size = 0;
            if (dto.WriteContent is not null)
            {
                relativePath = AppFileStore.NewPath(Folder, ".zip");
                size = await files.WriteAsync(relativePath, dto.WriteContent, cancellationToken);
            }

            // Den nyeste upload af et kursus gælder.
            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
            var old = dbContext.CourseImports.Where(x => x.Slug == dto.Slug);
            oldFiles = await old.Where(x => x.RelativePath != null).Select(x => x.RelativePath!).ToListAsync(cancellationToken);
            await old.ExecuteDeleteAsync(cancellationToken);
            dbContext.CourseImports.Add(dto.ToEntity(relativePath, size));
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            dbContext.ChangeTracker.Clear();
            files.Delete(relativePath is null ? [] : [relativePath]);
            throw;
        }

        files.Delete(oldFiles);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var import = await dbContext.CourseImports.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (import is null || await dbContext.CourseImports.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) == 0)
        {
            return false;
        }

        files.Delete(import.RelativePath is null ? [] : [import.RelativePath]);
        return true;
    }

    public async Task<int> DeleteOlderThanAsync(DateTime createdBeforeUtc, CancellationToken cancellationToken = default)
    {
        var ids = await dbContext.CourseImports.Where(x => x.CreatedAt < createdBeforeUtc).Select(x => x.Id).ToListAsync(cancellationToken);
        foreach (var id in ids)
        {
            await DeleteAsync(id, cancellationToken);
        }

        var known = await dbContext.CourseImports.Where(x => x.RelativePath != null).Select(x => x.RelativePath!).ToHashSetAsync(cancellationToken);
        files.DeleteOrphans(Folder, known);
        return ids.Count;
    }
}
