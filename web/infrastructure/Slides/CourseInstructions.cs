namespace web.Infrastructure.Slides;

/// <summary>AI-instruksen fra documents/, som csproj lægger ind i assembly'en, så den altid passer til den kørende version.</summary>
public static class CourseInstructions
{
    public const string FileName = "undervisnings-instructions.md";

    public static Stream OpenRead() =>
        typeof(CourseInstructions).Assembly.GetManifestResourceStream("Documents." + FileName)
        ?? throw new InvalidOperationException($"{FileName} is missing in the assembly.");
}
