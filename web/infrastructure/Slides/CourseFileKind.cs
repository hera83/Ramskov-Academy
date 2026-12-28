namespace web.Infrastructure.Slides;

public enum CourseFileKind
{
    /// <summary>assets/: forside, billeder og video til slides og dokumenter.</summary>
    Asset,

    /// <summary>kursister/: det, kursisterne må få.</summary>
    Student,

    /// <summary>underviser/: det, kun underviseren skal have.</summary>
    Instructor
}
