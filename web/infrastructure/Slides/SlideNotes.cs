using System.Globalization;
using System.Text.RegularExpressions;

namespace web.Infrastructure.Slides;

/// <summary>Læser underviserens noter. De er altid tekst og aldrig HTML.</summary>
public static partial class SlideNotes
{
    /// <summary>
    /// Tager linjen "Tid: N min." ud af en note fra format 1, hvor tiden stod i teksten. Står der mere end tiden, fx om en pause, bliver resten.
    /// </summary>
    public static (string Notes, double? Minutes) TakeMinutes(string notes)
    {
        var match = TimeRegex().Match(notes);
        if (!match.Success)
        {
            return (notes, null);
        }

        var minutes = double.Parse(match.Groups["minutes"].Value.Replace(',', '.'), CultureInfo.InvariantCulture);
        var end = notes.IndexOf('\n', match.Index + match.Length);
        var line = end < 0 ? notes[match.Index..] : notes[match.Index..(end + 1)];
        var kept = OnlyTimeRegex().IsMatch(line.Trim()) ? string.Empty : notes[match.Groups["minutes"].Index..(match.Index + line.Length)];
        return ((notes[..match.Index] + kept + notes[(match.Index + line.Length)..]).Trim(), minutes);
    }

    /// <summary>Om noten har en linje med "Tid: N min.". Tiden hører til i feltet.</summary>
    public static bool HasTimeLine(string notes) => TimeRegex().IsMatch(notes);

    /// <summary>Deler noten op i tekst, weblinks og henvisninger til kursets filer. Delenes tekst er tilsammen præcis noten.</summary>
    public static List<SlideNotePart> Split(string notes, CourseReferences references)
    {
        List<SlideNotePart> parts = [];
        var position = 0;
        foreach (Match match in UrlRegex().Matches(notes))
        {
            var url = TrimUrl(match.Value);
            AddText(parts, notes[position..match.Index], references);
            parts.Add(new SlideNotePart { Text = url, Url = url });
            position = match.Index + url.Length;
        }

        AddText(parts, notes[position..], references);
        return parts;
    }

    /// <summary>Noten uden webadresser. En sti inde i en webadresse er ikke en henvisning til kursets filer.</summary>
    public static string WithoutUrls(string notes) => UrlRegex().Replace(notes, " ");

    private static void AddText(List<SlideNotePart> parts, string text, CourseReferences references)
    {
        var position = 0;
        foreach (var reference in references.Find(text).Where(x => !x.IsMissing))
        {
            if (reference.Index > position)
            {
                parts.Add(new SlideNotePart { Text = text[position..reference.Index] });
            }

            parts.Add(new SlideNotePart { Text = reference.Text, FilePath = reference.FilePath, FolderPath = reference.FolderPath });
            position = reference.Index + reference.Text.Length;
        }

        if (position < text.Length)
        {
            parts.Add(new SlideNotePart { Text = text[position..] });
        }
    }

    // Tegn, der hører til sætningen og ikke til adressen: "(se https://x.dk/a)." En parentes beholdes, når adressen selv åbner den.
    private static string TrimUrl(string url)
    {
        while (url.Length > 0 && (".,;:!?'*_".Contains(url[^1]) || (url[^1] is ')' or ']' && url.Count(x => x == url[^1]) > url.Count(x => x == (url[^1] == ')' ? '(' : '[')))))
        {
            url = url[..^1];
        }

        return url;
    }

    [GeneratedRegex(@"^[^\S\n]*Tid:\s*(?:ca\.\s*)?(?<minutes>[0-9]+(?:[.,][0-9]+)?)\s*min", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex TimeRegex();

    // Kun tiden og evt. en parentes, fx klokkeslæt eller "inkl. dialog".
    [GeneratedRegex(@"\ATid:\s*(?:ca\.\s*)?[0-9.,]+\s*min(?:utter|\.)?\s*(?:\([^)]*\))?\.?\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex OnlyTimeRegex();

    [GeneratedRegex(@"https?://[^\s<>""”“»«]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UrlRegex();
}
