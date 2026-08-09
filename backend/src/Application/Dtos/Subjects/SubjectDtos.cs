// DTOs for subjects. ClassId is required on create/update because a subject only
// exists inside a class (see Domain.Entities.Subject).
namespace Application.Dtos.Subjects;

public sealed record SubjectDto(Guid Id, string Name, string Code, Guid ClassId, string ClassName);

public sealed record CreateSubjectRequest(string Name, string Code, Guid ClassId);

public sealed record UpdateSubjectRequest(string Name, string Code, Guid ClassId);
