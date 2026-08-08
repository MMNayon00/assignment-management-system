namespace Domain.Entities;

public class Subject
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string Code { get; set; } = null!;

    // Subjects are scoped to a class: "Grade 9 Physics" is a distinct row from "Grade 10 Physics".
    public Guid ClassId { get; set; }
    public Class Class { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
