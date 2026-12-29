using System.Security.Cryptography;
using web.Managers.Courses.Dtos;
using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

/// <summary>Finder forskellene mellem et kursus og den upload, der skal erstatte det.</summary>
public static class CourseComparer
{
    public static async Task<CourseChangesDto> CompareAsync(CourseDto current, SaveCourseDto next, Func<CourseFileDto, Stream> openCurrent, CancellationToken cancellationToken)
    {
        var changes = new CourseChangesDto();
        CompareField("Titel", current.Title, next.Title, changes);
        CompareField("Beskrivelse", current.Description, next.Description, changes);
        CompareField("Kategori", current.Category, next.Category, changes);
        CompareField("Varighed", $"{current.DurationMinutes} min.", $"{next.DurationMinutes} min.", changes);
        CompareField("Forside", current.CoverPath ?? "ingen", next.CoverPath ?? "ingen", changes);
        if (changes.Changed.Count > 0)
        {
            changes.LostDetailsCorrectedAt = current.DetailsCorrectedAt;
        }

        if (CompareSlides(current.Slides, next.Slides, changes) || current.DurationMinutes != next.DurationMinutes)
        {
            changes.LostSlidesCorrectedAt = current.SlidesCorrectedAt;
        }

        var files = current.Files.ToDictionary(x => x.CoursePath, StringComparer.Ordinal);
        foreach (var file in next.Files)
        {
            if (!files.Remove(file.CoursePath, out var old))
            {
                changes.Added.Add(file.CoursePath);
            }
            else if (!await SameContentAsync(() => openCurrent(old), file.OpenRead, cancellationToken))
            {
                changes.Changed.Add(file.CoursePath);
                AddLost(old, changes);
            }
        }

        changes.Removed.AddRange(files.Keys);
        foreach (var file in files.Values)
        {
            AddLost(file, changes);
        }

        return changes;
    }

    private static void AddLost(CourseFileDto file, CourseChangesDto changes)
    {
        if (file.CorrectedAt is not null)
        {
            changes.LostDocuments.Add(file);
        }
    }

    private static void CompareField(string label, string current, string next, CourseChangesDto changes)
    {
        if (current != next)
        {
            changes.Changed.Add($"{label}: {current} → {next}");
        }
    }

    /// <returns>Om noget i de nuværende slides forsvinder eller bliver anderledes. Nye slides tæller ikke med.</returns>
    private static bool CompareSlides(List<CourseSlideDto> current, List<CourseSlideDto> next, CourseChangesDto changes)
    {
        var old = current.ToDictionary(x => x.FilePath, StringComparer.Ordinal);
        // Både en anden rækkefølge og et fjernet slide gør de to lister forskellige.
        var isLost = !current.Select(x => x.FilePath).SequenceEqual(next.Select(x => x.FilePath).Where(old.ContainsKey).ToList());
        foreach (var slide in next)
        {
            var name = $"Slide {slide.Number}: {slide.Title}";
            if (!old.Remove(slide.FilePath, out var before))
            {
                changes.Added.Add(name);
                continue;
            }

            List<string> parts = [];
            if (before.Html != slide.Html) parts.Add("indhold");
            if (before.Title != slide.Title) parts.Add("titel");
            if (before.Notes != slide.Notes) parts.Add("noter");
            if (before.Minutes != slide.Minutes) parts.Add($"tid: {Minutes(before)} → {Minutes(slide)}");
            isLost |= parts.Count > 0;
            if (before.Number != slide.Number) parts.Add($"flyttet fra nr. {before.Number}");
            if (parts.Count > 0)
            {
                changes.Changed.Add($"{name} ({string.Join(", ", parts)})");
            }
        }

        changes.Removed.AddRange(old.Values.Select(x => $"Slide {x.Number}: {x.Title}"));
        return isLost;
    }

    private static string Minutes(CourseSlideDto slide) => slide.Minutes is { } minutes ? $"{minutes:0.##} min." : "ingen";

    private static async Task<bool> SameContentAsync(Func<Stream> first, Func<Stream> second, CancellationToken cancellationToken)
    {
        await using var a = first();
        await using var b = second();
        var hashA = await SHA256.HashDataAsync(a, cancellationToken);
        var hashB = await SHA256.HashDataAsync(b, cancellationToken);
        return hashA.AsSpan().SequenceEqual(hashB);
    }
}
