namespace web.Infrastructure.Documents;

/// <summary>Hvor et link eller et billede i et dokument fører hen.</summary>
public class MarkdownLink
{
    public string Url { get; set; } = string.Empty;

    /// <summary>Sat, når linket er et andet Markdown-dokument i kurset, som kan læses på siden.</summary>
    public Guid? DocumentId { get; set; }
}
