namespace Domain.Entities;

/// <summary>
/// A subject as taught to one specific class.
///
/// Note this is deliberately NOT a global catalogue: "Grade 9 Physics" and
/// "Grade 10 Physics" are two separate rows. Scoping a subject to a class keeps
/// assignments, teacher allocations and permission checks to a single simple
/// relationship instead of a class-x-subject cross-reference table.
/// </summary>
public class Subject
{
    public Guid Id { get; set; }

    /// <summary>Display name, e.g. "Physics".</summary>
    public string Name { get; set; } = null!;

    /// <summary>Short code, e.g. "PHY9". Unique per class (see SubjectConfiguration).</summary>
    public string Code { get; set; } = null!;

    // Subjects are scoped to a class: "Grade 9 Physics" is a distinct row from "Grade 10 Physics".
    /// <summary>Owning class. Required — a subject cannot exist on its own.</summary>
    public Guid ClassId { get; set; }

    /// <summary>Navigation to the owning class; populated by EF when the query includes it.</summary>
    public Class Class { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
