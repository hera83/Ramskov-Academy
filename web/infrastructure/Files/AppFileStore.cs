namespace web.Infrastructure.Files;

/// <summary>Skriver, åbner og sletter filer i app_files/. Kun repositories bruger den, for de ejer også rækkerne.</summary>
public class AppFileStore(IWebHostEnvironment environment, ILogger<AppFileStore> logger)
{
    private static readonly TimeSpan OrphanAge = TimeSpan.FromHours(1);

    private string Root => Path.Combine(environment.ContentRootPath, "app_files");

    public static string NewPath(string folder, string extension) => $"{folder}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";

    public string AbsolutePath(string relativePath) => Path.Combine(Root, relativePath.Replace('/', Path.DirectorySeparatorChar));

    public Stream OpenRead(string relativePath) =>
        new FileStream(AbsolutePath(relativePath), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    /// <summary>Skriver en ny fil og returnerer dens størrelse.</summary>
    public async Task<long> WriteAsync(string relativePath, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken)
    {
        var path = AbsolutePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using (var target = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true))
        {
            await write(target, cancellationToken);
        }

        return new FileInfo(path).Length;
    }

    /// <summary>En fil, der er i brug (fx en download), kan ikke altid slettes. Den fjernes senere af DeleteOrphans.</summary>
    public void Delete(IEnumerable<string> relativePaths)
    {
        foreach (var relativePath in relativePaths)
        {
            try
            {
                File.Delete(AbsolutePath(relativePath));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                logger.LogWarning(ex, "Could not delete {File}. It will be removed later", relativePath);
            }
        }
    }

    /// <summary>Sletter filer uden række. Kun filer over en time gamle: en nyere kan høre til et gem, der er i gang.</summary>
    public int DeleteOrphans(string folder, IReadOnlySet<string> known)
    {
        var directory = new DirectoryInfo(Path.Combine(Root, folder));
        if (!directory.Exists)
        {
            return 0;
        }

        var oldest = DateTime.UtcNow - OrphanAge;
        var orphans = directory.EnumerateFiles()
            .Where(x => x.Name != ".gitkeep" && x.LastWriteTimeUtc < oldest && x.CreationTimeUtc < oldest)
            .Select(x => $"{folder}/{x.Name}")
            .Where(x => !known.Contains(x))
            .ToList();
        Delete(orphans);
        return orphans.Count;
    }
}
