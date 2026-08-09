namespace Domain.Enums;

/// <summary>
/// The three kinds of account in the system. Every authorization decision in the
/// Application layer starts by looking at this value.
///
/// The numbers are explicit and must never be reordered: they are what gets stored
/// in the database column, so changing them would silently re-label existing rows.
/// </summary>
public enum UserRole
{
    /// <summary>Full access: manages classes, subjects, users and teacher allocations.</summary>
    Admin = 1,

    /// <summary>Creates and grades assignments, but only for subject/class pairs allocated to them.</summary>
    Teacher = 2,

    /// <summary>Sees published assignments for their own class and submits answers.</summary>
    Student = 3
}
