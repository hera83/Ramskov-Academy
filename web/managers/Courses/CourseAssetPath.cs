using web.Extensions;
using web.Infrastructure.Slides;
using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses;

public static class CourseAssetPath
{
    /// <summary>En ledig sti i assets/ til en uploadet fil. Kan navnet ikke bruges, hedder filen billede. Typen er ikke kontrolleret.</summary>
    public static string Create(CourseDto course, string fileName)
    {
        var name = fileName.ToSafeFileName();
        var path = CourseFormat.AssetFolder + (name.StartsWith('.') || !CourseFormat.IsValidPath(CourseFormat.AssetFolder + name) ? "billede" + Path.GetExtension(fileName).ToLowerInvariant() : name);
        return CourseUpgrader.UniquePath(path, x => course.Files.Any(f => f.CoursePath.Equals(x, StringComparison.OrdinalIgnoreCase)));
    }
}
