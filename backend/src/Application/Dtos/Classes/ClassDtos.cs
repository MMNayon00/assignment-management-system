namespace Application.Dtos.Classes;

public sealed record ClassDto(Guid Id, string Name, string Code, int SubjectCount, int StudentCount);

public sealed record CreateClassRequest(string Name, string Code);

public sealed record UpdateClassRequest(string Name, string Code);
