using System.IO.Compression;
using web.Infrastructure.Slides;

namespace web.Managers.Courses;

/// <summary>Kontrollerer, at et dokument er helt og er den type, som filnavnet siger.</summary>
public static class CourseDocumentChecker
{
    // En Office-fil er en ZIP med en indholdsliste og en mappe med selve dokumentet.
    private static readonly Dictionary<string, string> OfficeFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        [".docx"] = "word/",
        [".xlsx"] = "xl/",
        [".pptx"] = "ppt/"
    };

    private static readonly Dictionary<string, byte[]> Signatures = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = [0x89, 0x50, 0x4E, 0x47],
        [".jpg"] = [0xFF, 0xD8, 0xFF],
        [".jpeg"] = [0xFF, 0xD8, 0xFF],
        [".gif"] = "GIF8"u8.ToArray(),
        [".webm"] = [0x1A, 0x45, 0xDF, 0xA3],
        [".zip"] = "PK"u8.ToArray()
    };

    /// <param name="fileName">Navnet, som indholdet skal passe til.</param>
    /// <param name="stream">Indholdet. Strømmen skal kunne spoles.</param>
    public static bool IsValid(string fileName, Stream stream)
    {
        var extension = Path.GetExtension(fileName);
        return OfficeFolders.TryGetValue(extension, out var folder) ? IsOfficeFile(stream, folder)
            : Signatures.TryGetValue(extension, out var signature) ? Head(stream, signature.Length).SequenceEqual(signature)
            : extension.ToLowerInvariant() switch
            {
                ".pdf" => Head(stream, 1024).IndexOf("%PDF-"u8) >= 0 && Tail(stream, 2048).IndexOf("%%EOF"u8) >= 0,
                ".webp" => Head(stream, 12) is var head && head.StartsWith("RIFF"u8) && head.EndsWith("WEBP"u8),
                ".mp4" => Head(stream, 8).EndsWith("ftyp"u8),
                ".txt" or ".md" or ".csv" => IsText(Head(stream, 64 * 1024)),
                _ => true
            };
    }

    private static bool IsOfficeFile(Stream stream, string folder)
    {
        try
        {
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
            if (archive.GetEntry("[Content_Types].xml") is null || !archive.Entries.Any(x => x.FullName.StartsWith(folder, StringComparison.Ordinal)) ||
                archive.Entries.Sum(x => x.Length) > CourseLimits.MaxUnpackedBytes)
            {
                return false;
            }

            // Alt læses, så en afkortet eller beskadiget fil bliver fundet.
            foreach (var entry in archive.Entries)
            {
                using var content = entry.Open();
                content.CopyTo(Stream.Null);
            }

            return true;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or NotSupportedException or ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    // Tekst har ingen nul-bytes, medmindre den er gemt som UTF-16.
    private static bool IsText(ReadOnlySpan<byte> head) =>
        head.IndexOf((byte)0) < 0 || head.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE]) || head.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF]);

    private static Span<byte> Head(Stream stream, int length) => Read(stream, 0, length);

    private static Span<byte> Tail(Stream stream, int length) => Read(stream, Math.Max(0, stream.Length - length), length);

    private static Span<byte> Read(Stream stream, long position, int length)
    {
        var buffer = new byte[length];
        stream.Position = position;
        return buffer.AsSpan(0, stream.ReadAtLeast(buffer, length, throwOnEndOfStream: false));
    }
}
