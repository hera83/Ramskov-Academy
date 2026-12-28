using System.IO.Compression;

namespace web.Managers.Courses;

/// <summary>Deler en ZIP op i kursusmapper. En ZIP af hele mappen courses/ virker også.</summary>
public static class CoursePackageSplitter
{
    private const string OuterFolder = "courses";

    /// <returns>Kurserne, eller en fejl, der afviser hele ZIP-filen.</returns>
    public static (List<CoursePackage> Packages, List<string> SkippedFiles, string? Error) Split(
        ZipArchive archive, long maxUnpackedBytes = CourseLimits.MaxUnpackedBytes)
    {
        List<(string[] Parts, ZipArchiveEntry Entry)> files = [];
        long total = 0;
        foreach (var entry in archive.Entries)
        {
            // Windows PowerShell skriver \ i stierne.
            var path = entry.FullName.Replace('\\', '/');
            if (path.EndsWith('/') || IsSystemFile(path))
            {
                continue;
            }

            if (entry.IsEncrypted)
            {
                return Fail("ZIP-filen er beskyttet med en adgangskode.");
            }

            var parts = path.Split('/');
            if (parts[0] is "" or "." or ".." || parts[0].Contains(':'))
            {
                return Fail($"ZIP-filen har en usikker sti: {path}");
            }

            total += entry.Length;
            if (total > maxUnpackedBytes)
            {
                return Fail($"ZIP-filen fylder over {maxUnpackedBytes / (1024 * 1024 * 1024.0):0.##} GB, når den er pakket ud.");
            }

            files.Add((parts, entry));
        }

        if (files.Any(x => x.Parts is ["course.json"]))
        {
            return Fail("course.json ligger direkte i ZIP-filen. Pak selve kursusmappen, så ZIP-filen har mappen med kursets ID i roden.");
        }

        if (files.Any(x => x.Parts.Length > 2 && x.Parts[0] == OuterFolder) && !files.Any(x => x.Parts is [OuterFolder, "course.json"]))
        {
            files = [.. files.Select(x => x.Parts[0] == OuterFolder ? (x.Parts[1..], x.Entry) : x)];
        }

        Dictionary<string, CoursePackage> packages = new(StringComparer.Ordinal);
        Dictionary<string, HashSet<string>> seen = new(StringComparer.Ordinal);
        List<string> skipped = [];
        foreach (var (parts, entry) in files)
        {
            if (parts.Length == 1)
            {
                skipped.Add(parts[0]);
                continue;
            }

            if (!packages.TryGetValue(parts[0], out var package))
            {
                packages[parts[0]] = package = new CoursePackage { FolderName = parts[0] };
                seen[parts[0]] = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            var path = string.Join('/', parts[1..]);
            if (seen[parts[0]].Add(path))
            {
                package.Files[path] = entry;
            }
            else
            {
                package.DuplicatePaths.Add(path);
            }
        }

        return packages.Count == 0
            ? Fail("ZIP-filen har ingen kursusmappe. Der skal være én mappe pr. kursus, og mappens navn er kursets ID.")
            : ([.. packages.Values.OrderBy(x => x.FolderName, StringComparer.Ordinal)], skipped, null);

        static (List<CoursePackage>, List<string>, string?) Fail(string error) => ([], [], error);
    }

    private static bool IsSystemFile(string path)
    {
        var name = path[(path.LastIndexOf('/') + 1)..];
        return path.StartsWith("__MACOSX/", StringComparison.Ordinal) || path.Contains("/__MACOSX/", StringComparison.Ordinal) ||
            name.StartsWith("._", StringComparison.Ordinal) || name is ".DS_Store" ||
            name.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase) || name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase);
    }
}
