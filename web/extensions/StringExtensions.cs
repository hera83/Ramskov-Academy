using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace web.Extensions;

public static partial class StringExtensions
{
    /// <summary>
    /// Et filnavn med små bogstaver, tal, bindestreger og understregninger, fx "Øvelse 6 – prompts.docx" til oevelse-6-prompts.docx.
    /// Tomt, hvis navnet ikke har noget, der kan bruges.
    /// </summary>
    public static string ToSafeFileName(this string fileName, int maxLength = 100)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var name = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant()
            .Replace("æ", "ae").Replace("ø", "oe").Replace("å", "aa").Replace("a\u030a", "aa")
            .Normalize(NormalizationForm.FormD);
        // Accenter er nu selvstændige tegn og falder væk, så é bliver til e.
        name = string.Concat(name.Where(x => CharUnicodeInfo.GetUnicodeCategory(x) != UnicodeCategory.NonSpacingMark));
        name = UnsafeRegex().Replace(name, "-").Trim('-', '_');
        name = name[..Math.Min(name.Length, maxLength - extension.Length)].TrimEnd('-', '_');
        return name.Length == 0 ? string.Empty : name + extension;
    }

    [GeneratedRegex("[^a-z0-9_]+")]
    private static partial Regex UnsafeRegex();
}
