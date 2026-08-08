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
