using System.Globalization;
using System.Text.RegularExpressions;

namespace web.Infrastructure.Slides;

/// <summary>Læser underviserens noter. De er altid tekst og aldrig HTML.</summary>
public static partial class SlideNotes
{
    /// <summary>Minutterne fra linjen "Tid: N min.", eller null, hvis noten ikke har en.</summary>
    public static double? PlannedMinutes(string notes)
    {
        var match = TimeRegex().Match(notes);
        return match.Success ? double.Parse(match.Groups[1].Value.Replace(',', '.'), CultureInfo.InvariantCulture) : null;
    }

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

    [GeneratedRegex(@"^\s*Tid:\s*(?:ca\.\s*)?([0-9]+(?:[.,][0-9]+)?)\s*min", RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex TimeRegex();

    [GeneratedRegex(@"https?://[^\s<>""”“»«]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UrlRegex();
}
