using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// A piece of homework set by a teacher for one subject of one class.
///
/// Lifecycle: created as <see cref="AssignmentStatus.Draft"/> (private to the author),
/// then published so students in <see cref="ClassId"/> can see it and submit answers
/// against it until <see cref="Deadline"/> passes.
/// </summary>
public class Assignment
{
    public Guid Id { get; set; }

    public string Title { get; set; } = null!;

    /// <summary>The task text students read. Plain text, no markup rendering.</summary>
    public string Description { get; set; } = null!;

    /// <summary>
    /// Cut-off instant, stored in UTC. Submissions arriving after this are still
    /// accepted but flagged with Submission.IsLate.
    /// </summary>
    public DateTime Deadline { get; set; }

    /// <summary>Upper bound for grading — a teacher cannot award more marks than this.</summary>
    public int MaxMarks { get; set; }

    /// <summary>Draft = hidden from students; Published = live.</summary>
    public AssignmentStatus Status { get; set; } = AssignmentStatus.Draft;

    /// <summary>Which class this is set for. Used to decide which students can see it.</summary>
    public Guid ClassId { get; set; }
    public Class Class { get; set; } = null!;

    /// <summary>Which subject it belongs to. Together with ClassId this must match a TeacherAssignment.</summary>
    public Guid SubjectId { get; set; }
    public Subject Subject { get; set; } = null!;

    /// <summary>Author. Only this teacher (or an admin) may edit, publish or delete it.</summary>
    public Guid CreatedByTeacherId { get; set; }
    public User CreatedByTeacher { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    /// <summary>Answers handed in by students. Cascade-deleted with the assignment.</summary>
    public ICollection<Submission> Submissions { get; set; } = new List<Submission>();
}
