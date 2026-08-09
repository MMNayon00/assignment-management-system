using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// One account, covering all three roles (admin, teacher, student) in a single table.
/// A single table keeps login simple: one email lookup, one password check, and the
/// <see cref="Role"/> value then decides what the caller is allowed to do.
/// </summary>
public class User
{
    public Guid Id { get; set; }

    public string FullName { get; set; } = null!;

    /// <summary>Login identifier. Stored lower-cased and uniquely indexed (see UserConfiguration).</summary>
    public string Email { get; set; } = null!;

    /// <summary>
    /// BCrypt hash of the password — never the password itself. Produced and checked
    /// by BcryptPasswordHasher, and never returned by any DTO.
    /// </summary>
    public string PasswordHash { get; set; } = null!;

    /// <summary>Drives every authorization decision in the Application services.</summary>
    public UserRole Role { get; set; }

    /// <summary>
    /// Soft on/off switch. Deactivated users stay in the database (so their old
    /// assignments and submissions keep their author) but are refused at login.
    /// </summary>
    public bool IsActive { get; set; } = true;

    // Only populated for students; teachers and admins are not tied to a single class.
    /// <summary>
    /// The student's class. Null for teachers and admins — a teacher's reach is
    /// expressed through <see cref="TeacherAssignment"/> rows instead.
    /// </summary>
    public Guid? ClassId { get; set; }

    /// <summary>Navigation to the student's class; null for non-students.</summary>
    public Class? Class { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
