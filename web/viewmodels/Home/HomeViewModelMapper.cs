using System.Text.RegularExpressions;
using web.Repositories.Courses.Dtos;

namespace web.ViewModels.Home;

public static partial class HomeViewModelMapper
{
    private const int ToneCount = 3;

    /// <summary>Kurserne sorteret efter titel med dansk alfabet.</summary>
    public static IndexHomeViewModel ToIndexHomeViewModel(this List<CourseListItemDto> courses) => new()
    {
        Courses = [.. courses.OrderBy(x => x.Title, StringComparer.CurrentCulture).Select((x, index) => new CourseCardViewModel
        {
            Slug = x.Slug,
            Title = x.Title,
            Description = x.Description,
            Category = x.Category,
            DurationMinutes = x.DurationMinutes,
            SlideCount = x.SlideCount,
            CoverFileId = x.CoverFileId,
            Initials = Initials(x.Title),
            Tone = index % ToneCount
        })],
        Categories = [.. courses.Select(x => x.Category).Distinct().Order(StringComparer.CurrentCulture)]
    };

    /// <summary>Forbogstaverne i de tre første ord, eller de tre første tegn, når titlen kun er ét ord.</summary>
    public static string Initials(string title)
    {
        var words = OtherCharacters().Replace(title, " ").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var initials = words.Length switch
        {
            0 => "R",
            1 => words[0][..Math.Min(3, words[0].Length)],
            _ => string.Concat(words.Take(3).Select(x => x[0]))
        };
        return initials.ToUpperInvariant();
    }

    [GeneratedRegex(@"[^\p{L}\p{N}\s]")]
    private static partial Regex OtherCharacters();
}
