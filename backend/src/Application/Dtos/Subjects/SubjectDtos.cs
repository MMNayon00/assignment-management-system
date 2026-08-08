namespace Application.Dtos.Subjects;

public sealed record SubjectDto(Guid Id, string Name, string Code, Guid ClassId, string ClassName);

public sealed record CreateSubjectRequest(string Name, string Code, Guid ClassId);

public sealed record UpdateSubjectRequest(string Name, string Code, Guid ClassId);
