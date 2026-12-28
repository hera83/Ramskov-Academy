namespace web.Extensions;

public static class LongExtensions
{
    /// <summary>En filstørrelse til visning, fx 1,2 MB.</summary>
    public static string ToFileSize(this long bytes) => bytes switch
    {
        >= 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024 * 1024):0.#} GB",
        >= 1024 * 1024 => $"{bytes / (1024d * 1024):0.#} MB",
        >= 1024 => $"{bytes / 1024d:0} KB",
        _ => $"{bytes} byte"
    };
}
