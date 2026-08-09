using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// One student's answer to one assignment. A unique index on
/// (AssignmentId, StudentId) enforces one submission per student per assignment —
/// resubmitting edits the existing row rather than inserting a second one.
/// </summary>
public class Submission
{
    public Guid Id { get; set; }

    public Guid AssignmentId { get; set; }
    public Assignment Assignment { get; set; } = null!;

    /// <summary>The author. Always a user with Role = Student.</summary>
    public Guid StudentId { get; set; }
    public User Student { get; set; } = null!;

    /// <summary>The answer body typed by the student.</summary>
    public string AnswerText { get; set; } = null!;

    // Modelled for completeness; the current UI only captures text answers.
    /// <summary>Optional attachment link. Reserved for a future file-upload feature.</summary>
    public string? FileUrl { get; set; }

    /// <summary>When it was first handed in (UTC). Not moved by later edits.</summary>
    public DateTime SubmittedAt { get; set; }

    /// <summary>
    /// Computed once at submission time by comparing the clock against the assignment
    /// deadline. Stored rather than recalculated so the verdict cannot drift if the
    /// teacher later changes the deadline.
    /// </summary>
    public bool IsLate { get; set; }

    public SubmissionStatus Status { get; set; } = SubmissionStatus.Submitted;

    /// <summary>Awarded marks, 0..Assignment.MaxMarks. Null until graded.</summary>
    public int? Marks { get; set; }

    /// <summary>Optional teacher comment shown to the student alongside the marks.</summary>
    public string? Feedback { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
