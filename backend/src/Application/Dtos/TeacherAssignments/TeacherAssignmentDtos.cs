// DTOs for teacher allocations - the "who may teach what" records.
// The read shape resolves teacher/subject/class names so the admin table is readable;
// the create shape takes bare ids.
namespace Application.Dtos.TeacherAssignments;

public sealed record TeacherAssignmentDto(
    Guid Id,
    Guid TeacherId,
    string TeacherName,
    Guid SubjectId,
    string SubjectName,
    Guid ClassId,
    string ClassName);

public sealed record CreateTeacherAssignmentRequest(Guid TeacherId, Guid SubjectId, Guid ClassId);
