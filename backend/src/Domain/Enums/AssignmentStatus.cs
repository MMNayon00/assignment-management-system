namespace Domain.Enums;

/// <summary>
/// Publication state of an assignment. Students only ever see <see cref="Published"/>
/// ones; a draft is the teacher's private work-in-progress.
///
/// Values are explicit because they are persisted as integers (see the enum note in
/// <see cref="UserRole"/>).
/// </summary>
public enum AssignmentStatus
{
    /// <summary>Visible to its author and to admins only. Still fully editable.</summary>
    Draft = 1,

    /// <summary>Live for students in the target class. They can now submit against it.</summary>
    Published = 2
}
