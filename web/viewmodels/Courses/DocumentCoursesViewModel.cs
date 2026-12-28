namespace web.ViewModels.Courses;

/// <summary>Et Markdown-dokument som JSON til document.js.</summary>
public class DocumentCoursesViewModel
{
    public Guid Id { get; set; }
    public string FileName { get; set; } = string.Empty;

    /// <summary>Dokumentet som HTML fra MarkdownRenderer. Må sættes direkte ind på siden.</summary>
    public string Html { get; set; } = string.Empty;

    /// <summary>Teksten, der kan rettes. Null for dem, der kun må læse.</summary>
    public string? Text { get; set; }

    /// <summary>Den udgave af dokumentet, som teksten er fra.</summary>
    public string Version { get; set; } = string.Empty;
}
