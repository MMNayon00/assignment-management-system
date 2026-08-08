namespace Domain.Entities;

/// <summary>
/// Join entity expressing "teacher T teaches subject S for class C". Modelling the
/// allocation as its own row (rather than a flag on the user) lets one teacher cover
/// several subject/class pairs and keeps authorization a simple membership check.
/// </summary>
public class TeacherAssignment
{
    public Guid Id { get; set; }

    public Guid TeacherId { get; set; }
    public User Teacher { get; set; } = null!;

    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    public Guid ClassId { get; set; }
    public Class Class { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
}
