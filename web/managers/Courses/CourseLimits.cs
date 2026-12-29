using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

public static class CourseLimits
{
    /// <summary>Højst pr. upload, også med flere ZIP-filer.</summary>
    public const long MaxUploadBytes = 500L * 1024 * 1024;

    /// <summary>Højst udpakket pr. ZIP.</summary>
    public const long MaxUnpackedBytes = 2L * 1024 * 1024 * 1024;

    /// <summary>Højst for ét dokument, der uploades på kursussiden.</summary>
    public const long MaxDocumentBytes = 50L * 1024 * 1024;

    /// <summary>Højst for et nyt billede til kursusoversigten, som henter alle kursers billeder på én gang.</summary>
    public const long MaxCoverBytes = 10L * 1024 * 1024;

    /// <summary>Højst for et Markdown-dokument, der skal vises og rettes på siden.</summary>
    public const int MaxMarkdownBytes = 2 * 1024 * 1024;

    public const int MaxFilesPerCourse = 2000;
    public const int MaxManifestBytes = 10 * 1024 * 1024;
    public const int MaxSlideBytes = 1024 * 1024;

    /// <summary>Slides og course.json tæller med, så kurset stadig kan uploades igen som ZIP.</summary>
    public static bool HasRoomForFile(CourseDto course) => course.Files.Count + course.Slides.Count + 1 < MaxFilesPerCourse;
}
