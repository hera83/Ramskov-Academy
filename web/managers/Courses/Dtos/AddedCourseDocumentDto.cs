using web.Repositories.Courses.Dtos;

namespace web.Managers.Courses.Dtos;

public class AddedCourseDocumentDto
{
    public SaveCourseDocumentResult Result { get; set; }

    /// <summary>Det nye dokument, eller ved AlreadyExists det, der har navnet i forvejen.</summary>
    public CourseFileDto? File { get; set; }
}
