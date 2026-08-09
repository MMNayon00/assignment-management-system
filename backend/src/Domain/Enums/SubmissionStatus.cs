namespace Domain.Enums;

/// <summary>
/// Where a student's submission sits in the grading workflow.
///
/// Normal path:      Submitted -> Graded
/// Rework path:      Submitted -> ReturnedForResubmission -> Submitted -> Graded
///
/// Values are explicit because they are persisted as integers (see the enum note in
/// <see cref="UserRole"/>).
/// </summary>
public enum SubmissionStatus
{
    /// <summary>Handed in and waiting for the teacher to look at it.</summary>
    Submitted = 1,

    /// <summary>Teacher has awarded marks; the student can see the score and feedback.</summary>
    Graded = 2,

    /// <summary>Teacher sent it back — the student is expected to edit and hand it in again.</summary>
    ReturnedForResubmission = 3
}
