// DTOs for class management. ClassDto carries pre-counted subject and student
// totals so the admin list can show them without the client making extra calls.
namespace Application.Dtos.Classes;

public sealed record ClassDto(Guid Id, string Name, string Code, int SubjectCount, int StudentCount);

public sealed record CreateClassRequest(string Name, string Code);

public sealed record UpdateClassRequest(string Name, string Code);
