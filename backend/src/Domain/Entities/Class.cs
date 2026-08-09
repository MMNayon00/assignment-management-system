namespace Domain.Entities;

/// <summary>
/// A class/section such as "Grade 9 - A". This is the top of the data hierarchy:
///
///     Class -> Subjects -> Assignments -> Submissions
///                \-> Students (users whose ClassId points here)
///
/// Almost every permission check ends up asking "is this row in a class the caller
/// is connected to?", which is why ClassId is carried on so many other entities.
/// </summary>
public class Class
{
    /// <summary>Primary key. Generated in code (Guid) rather than by the database.</summary>
    public Guid Id { get; set; }

    /// <summary>Human-readable name shown in the UI, e.g. "Grade 9 - A".</summary>
    public string Name { get; set; } = null!;

    /// <summary>Short unique code, e.g. "G9A". Unique index is declared in ClassConfiguration.</summary>
    public string Code { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // --- Navigation properties -------------------------------------------------
    // These are not columns. EF Core fills them in when a query asks for them
    // (via Include or a projection), and they let us write class.Subjects instead
    // of a manual join.

    /// <summary>Subjects taught to this class.</summary>
    public ICollection<Subject> Subjects { get; set; } = new List<Subject>();

    /// <summary>Users with Role = Student who belong to this class.</summary>
    public ICollection<User> Students { get; set; } = new List<User>();
}
