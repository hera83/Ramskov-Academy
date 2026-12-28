namespace web.Repositories.CourseImports.Dtos;

/// <summary>Resultatet af kontrollen af et uploadet kursus.</summary>
public class CourseImportReportDto
{
    /// <summary>Fejl, som gør, at kurset ikke kan importeres.</summary>
    public List<string> Errors { get; set; } = [];

    /// <summary>Ting, administratoren kan vælge at acceptere.</summary>
    public List<string> Warnings { get; set; } = [];

    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int DurationMinutes { get; set; }
    public double PlannedSlideMinutes { get; set; }
    public int SlideCount { get; set; }
    public int AssetCount { get; set; }
    public int MaterialCount { get; set; }
    public int ExerciseCount { get; set; }
    public int ExerciseFileCount { get; set; }
}
