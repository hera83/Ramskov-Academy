namespace web.Data.Models;

public enum CourseFileKind
{
    /// <summary>assets/: forside, billeder og video.</summary>
    Asset,

    /// <summary>materialer/: kursistmateriale, instruktørguide og andre dokumenter.</summary>
    Material,

    /// <summary>oevelser/*: øvelsesark.</summary>
    Exercise,

    /// <summary>oevelser/&lt;mappe&gt;/: arbejdsfiler til øvelserne.</summary>
    ExerciseFile
}
