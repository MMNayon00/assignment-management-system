namespace Domain.Entities;

/// <summary>
/// Join entity expressing "teacher T teaches subject S for class C". Modelling the
/// allocation as its own row (rather than a flag on the user) lets one teacher cover
/// several subject/class pairs and keeps authorization a simple membership check.
///
/// Read it as an access-control list for teachers: before a teacher may create or
/// grade anything, the services ask "does a row exist linking this teacher to this
/// subject and class?" (see AssignmentService.EnsureTeacherOwnsAllocation).
///
/// Careful with the name — this is a *teaching allocation*, not the homework
/// <see cref="Assignment"/> entity.
/// </summary>
public class TeacherAssignment
{
    public Guid Id { get; set; }

    /// <summary>The teacher being granted access. Expected to be a user with Role = Teacher.</summary>
    public Guid TeacherId { get; set; }
    public User Teacher { get; set; } = null!;

    /// <summary>The subject they may teach.</summary>
    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    /// <summary>
    /// The class they may teach it to. Denormalised from the subject (a subject already
    /// knows its class) so the permission check is a single-row lookup with no join.
    /// </summary>
    public Guid ClassId { get; set; }
    public Class Class { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
