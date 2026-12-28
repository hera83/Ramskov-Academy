namespace web.Data.Models;

/// <summary>Et uploadet kursus, der venter på godkendelse. Der er højst ét pr. kursus: det nyeste.</summary>
public class CourseImport : EntityBase
{
    /// <summary>Kursusmappens navn i ZIP-filen. Er det ikke et gyldigt kursus-ID, står det som en fejl i rapporten.</summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>CourseImportReportDto som JSON.</summary>
    public string Report { get; set; } = string.Empty;

    public bool HasErrors { get; set; }
    public Guid? UploadedByUserId { get; set; }

    /// <summary>Navnet på den ZIP, kurset kom fra.</summary>
    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Kursets egen ZIP, relativt til app_files/. Et kursus med fejl kan ikke importeres og har derfor ingen fil.</summary>
    public string? RelativePath { get; set; }

    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
}
