using Application.Abstractions;
using Domain.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent seeding: every insert is guarded by an existence check keyed on the fixed
/// <see cref="SeedIds"/>, so running it repeatedly (e.g. on every dev startup) never
/// duplicates rows and never overwrites data an evaluator may have changed.
/// </summary>
public sealed class DatabaseSeeder
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IClock _clock;

    public DatabaseSeeder(AppDbContext db, IPasswordHasher hasher, IClock clock)
    {
        _db = db;
        _hasher = hasher;
        _clock = clock;
    }

    /// <summary>
    /// Fills an empty database with a coherent demo world: two classes, three subjects,
    /// seven users, teaching allocations, five assignments and three submissions.
    ///
    /// Order matters — each step depends on the ids created by the ones above it
    /// (users need classes, assignments need subjects, submissions need assignments).
    ///
    /// Everything is staged in memory first and written in a single SaveChangesAsync at
    /// the end, so seeding either fully succeeds or leaves nothing behind.
    /// </summary>
    public async Task SeedAsync(CancellationToken ct = default)
    {
        var now = _clock.UtcNow;

        await SeedClassesAsync(ct);
        await SeedSubjectsAsync(now, ct);
        await SeedUsersAsync(now, ct);
        await SeedTeacherAssignmentsAsync(now, ct);
        await SeedAssignmentsAsync(now, ct);
        await SeedSubmissionsAsync(now, ct);
        await SeedSettingsAsync(now, ct);

        await _db.SaveChangesAsync(ct);
    }

    private async Task SeedClassesAsync(CancellationToken ct)
    {
        await AddIfMissing<Class>(SeedIds.Grade9, ct, id => new Class
        {
            Id = id, Name = "Grade 9", Code = "G9", CreatedAt = _clock.UtcNow, UpdatedAt = _clock.UtcNow
        });
        await AddIfMissing<Class>(SeedIds.Grade10, ct, id => new Class
        {
            Id = id, Name = "Grade 10", Code = "G10", CreatedAt = _clock.UtcNow, UpdatedAt = _clock.UtcNow
        });
    }

    private async Task SeedSubjectsAsync(DateTime now, CancellationToken ct)
    {
        await AddIfMissing<Subject>(SeedIds.MathG9, ct, id => new Subject
        {
            Id = id, Name = "Mathematics", Code = "MATH", ClassId = SeedIds.Grade9, CreatedAt = now, UpdatedAt = now
        });
        await AddIfMissing<Subject>(SeedIds.PhysicsG9, ct, id => new Subject
        {
            Id = id, Name = "Physics", Code = "PHY", ClassId = SeedIds.Grade9, CreatedAt = now, UpdatedAt = now
        });
        await AddIfMissing<Subject>(SeedIds.MathG10, ct, id => new Subject
        {
            Id = id, Name = "Mathematics", Code = "MATH", ClassId = SeedIds.Grade10, CreatedAt = now, UpdatedAt = now
        });
    }

    /// <summary>
    /// The demo accounts. Passwords are hashed here exactly as they would be through the
    /// API, so logging in with the documented credentials exercises the real path.
    /// </summary>
    private async Task SeedUsersAsync(DateTime now, CancellationToken ct)
    {
        // Local function to avoid repeating the same seven-property initialiser per user.
        User Make(Guid id, string name, string email, string password, UserRole role, Guid? classId) => new()
        {
            Id = id,
            FullName = name,
            Email = email,
            PasswordHash = _hasher.Hash(password),
            Role = role,
            IsActive = true,
            ClassId = classId,
            CreatedAt = now,
            UpdatedAt = now
        };

        await AddIfMissing(SeedIds.Admin, ct, _ => Make(SeedIds.Admin, "Md. Rafiqul Islam", "admin@example.com", "Admin@123", UserRole.Admin, null));
        await AddIfMissing(SeedIds.Teacher1, ct, _ => Make(SeedIds.Teacher1, "Farhana Akter", "teacher@example.com", "Teacher@123", UserRole.Teacher, null));
        await AddIfMissing(SeedIds.Teacher2, ct, _ => Make(SeedIds.Teacher2, "Md. Shahidul Alam", "teacher2@example.com", "Teacher@123", UserRole.Teacher, null));
        await AddIfMissing(SeedIds.Student1, ct, _ => Make(SeedIds.Student1, "Tanvir Ahmed", "student@example.com", "Student@123", UserRole.Student, SeedIds.Grade9));
        await AddIfMissing(SeedIds.Student2, ct, _ => Make(SeedIds.Student2, "Sadia Islam", "student2@example.com", "Student@123", UserRole.Student, SeedIds.Grade9));
        await AddIfMissing(SeedIds.Student3, ct, _ => Make(SeedIds.Student3, "Rakibul Hasan", "student3@example.com", "Student@123", UserRole.Student, SeedIds.Grade10));
        await AddIfMissing(SeedIds.Student4, ct, _ => Make(SeedIds.Student4, "Mst. Nusrat Jahan", "student4@example.com", "Student@123", UserRole.Student, SeedIds.Grade10));
    }

    private async Task SeedTeacherAssignmentsAsync(DateTime now, CancellationToken ct)
    {
        // Teacher 1 covers both Grade 9 subjects; Teacher 2 covers Grade 10 Maths.
        // The split lets cross-account authorization be demonstrated end to end.
        await AddTeacherAssignment(SeedIds.Teacher1, SeedIds.MathG9, SeedIds.Grade9, now, ct);
        await AddTeacherAssignment(SeedIds.Teacher1, SeedIds.PhysicsG9, SeedIds.Grade9, now, ct);
        await AddTeacherAssignment(SeedIds.Teacher2, SeedIds.MathG10, SeedIds.Grade10, now, ct);
    }

    /// <summary>
    /// Five assignments chosen to cover every interesting state at once: two open, one
    /// for the other class, one still a draft, and one whose deadline has passed —
    /// so the UI can be exercised without hand-crafting data.
    /// </summary>
    private async Task SeedAssignmentsAsync(DateTime now, CancellationToken ct)
    {
        await AddIfMissing<Assignment>(SeedIds.AssignmentMathOpen, ct, id => new Assignment
        {
            Id = id, Title = "Quadratic Equations Worksheet",
            Description = "Solve the attached set of quadratic equations and show your working.",
            Deadline = now.AddDays(7), MaxMarks = 100, Status = AssignmentStatus.Published,
            ClassId = SeedIds.Grade9, SubjectId = SeedIds.MathG9, CreatedByTeacherId = SeedIds.Teacher1,
            CreatedAt = now, UpdatedAt = now
        });
        await AddIfMissing<Assignment>(SeedIds.AssignmentPhysicsOpen, ct, id => new Assignment
        {
            Id = id, Title = "Newton's Laws Lab Report",
            Description = "Write up the trolley experiment covering all three laws of motion.",
            Deadline = now.AddDays(10), MaxMarks = 50, Status = AssignmentStatus.Published,
            ClassId = SeedIds.Grade9, SubjectId = SeedIds.PhysicsG9, CreatedByTeacherId = SeedIds.Teacher1,
            CreatedAt = now, UpdatedAt = now
        });
        await AddIfMissing<Assignment>(SeedIds.AssignmentMathG10Open, ct, id => new Assignment
        {
            Id = id, Title = "Trigonometry Problem Set",
            Description = "Complete problems 1 to 20 from chapter 6.",
            Deadline = now.AddDays(5), MaxMarks = 80, Status = AssignmentStatus.Published,
            ClassId = SeedIds.Grade10, SubjectId = SeedIds.MathG10, CreatedByTeacherId = SeedIds.Teacher2,
            CreatedAt = now, UpdatedAt = now
        });
        await AddIfMissing<Assignment>(SeedIds.AssignmentDraft, ct, id => new Assignment
        {
            Id = id, Title = "Probability Basics (draft)",
            Description = "Introductory probability questions. Not yet published to students.",
            Deadline = now.AddDays(14), MaxMarks = 40, Status = AssignmentStatus.Draft,
            ClassId = SeedIds.Grade9, SubjectId = SeedIds.MathG9, CreatedByTeacherId = SeedIds.Teacher1,
            CreatedAt = now, UpdatedAt = now
        });
        await AddIfMissing<Assignment>(SeedIds.AssignmentPastDeadline, ct, id => new Assignment
        {
            Id = id, Title = "Algebra Revision (closed)",
            Description = "Revision set whose deadline has already passed.",
            Deadline = now.AddDays(-3), MaxMarks = 60, Status = AssignmentStatus.Published,
            ClassId = SeedIds.Grade9, SubjectId = SeedIds.MathG9, CreatedByTeacherId = SeedIds.Teacher1,
            CreatedAt = now.AddDays(-14), UpdatedAt = now.AddDays(-14)
        });
    }

    /// <summary>
    /// One submission per interesting status: graded, awaiting grading, and late.
    /// </summary>
    private async Task SeedSubmissionsAsync(DateTime now, CancellationToken ct)
    {
        // Graded submission by Student 1 on the open Maths assignment.
        await AddIfMissing<Submission>(SeedIds.SubmissionGraded, ct, id => new Submission
        {
            Id = id, AssignmentId = SeedIds.AssignmentMathOpen, StudentId = SeedIds.Student1,
            AnswerText = "My worked solutions for all ten quadratic equations are attached below...",
            SubmittedAt = now.AddDays(-1), IsLate = false, Status = SubmissionStatus.Graded,
            Marks = 82, Feedback = "Strong work. Watch your sign errors in questions 4 and 7.",
            CreatedAt = now.AddDays(-1), UpdatedAt = now
        });
        // Pending (ungraded) submission by Student 2 on the same assignment.
        await AddIfMissing<Submission>(SeedIds.SubmissionPending, ct, id => new Submission
        {
            Id = id, AssignmentId = SeedIds.AssignmentMathOpen, StudentId = SeedIds.Student2,
            AnswerText = "Here are my answers. I was unsure about the last two.",
            SubmittedAt = now.AddHours(-6), IsLate = false, Status = SubmissionStatus.Submitted,
            CreatedAt = now.AddHours(-6), UpdatedAt = now.AddHours(-6)
        });
        // Late submission by Student 1 on the closed assignment.
        await AddIfMissing<Submission>(SeedIds.SubmissionLate, ct, id => new Submission
        {
            Id = id, AssignmentId = SeedIds.AssignmentPastDeadline, StudentId = SeedIds.Student1,
            AnswerText = "Apologies for the late submission, my revision answers are below.",
            SubmittedAt = now.AddDays(-1), IsLate = true, Status = SubmissionStatus.Submitted,
            CreatedAt = now.AddDays(-1), UpdatedAt = now.AddDays(-1)
        });
    }

    /// <summary>Seeds the edit-before-deadline toggle as enabled.</summary>
    private async Task SeedSettingsAsync(DateTime now, CancellationToken ct)
    {
        if (!await _db.AppSettings.AnyAsync(s => s.Key == AppSettingKeys.AllowSubmissionEditBeforeDeadline, ct))
        {
            _db.AppSettings.Add(new AppSetting
            {
                Id = Guid.NewGuid(),
                Key = AppSettingKeys.AllowSubmissionEditBeforeDeadline,
                Value = "true",
                UpdatedAt = now
            });
        }
    }

    /// <summary>
    /// Allocation rows use random ids, so they are matched on the triple
    /// (teacher, subject, class) instead of a fixed id to stay idempotent.
    /// </summary>
    private async Task AddTeacherAssignment(Guid teacherId, Guid subjectId, Guid classId, DateTime now, CancellationToken ct)
    {
        var exists = await _db.TeacherAssignments.AnyAsync(
            t => t.TeacherId == teacherId && t.SubjectId == subjectId && t.ClassId == classId, ct);
        if (!exists)
        {
            _db.TeacherAssignments.Add(new TeacherAssignment
            {
                Id = Guid.NewGuid(),
                TeacherId = teacherId, SubjectId = subjectId, ClassId = classId,
                CreatedAt = now
            });
        }
    }

    /// <summary>
    /// The idempotency helper behind everything above: insert the row only if its id is
    /// not already present.
    ///
    /// EF.Property&lt;Guid&gt;(e, "Id") reads the Id property generically, which is what
    /// lets one method serve every entity type. The factory is a lambda so the row is
    /// only constructed when it is actually needed.
    /// </summary>
    private async Task AddIfMissing<T>(Guid id, CancellationToken ct, Func<Guid, T> factory) where T : class
    {
        if (!await _db.Set<T>().AnyAsync(e => EF.Property<Guid>(e, "Id") == id, ct))
            _db.Set<T>().Add(factory(id));
    }
}
