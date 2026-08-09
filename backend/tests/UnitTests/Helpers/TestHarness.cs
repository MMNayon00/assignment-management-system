using Application.Abstractions;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Helpers;

/// <summary>
/// Spins up a fresh SQLite in-memory database (real EF Core model, real constraints)
/// plus a controllable clock, and exposes a small fluent surface for arranging data.
/// Disposing closes the connection, which drops the database.
/// </summary>
public sealed class TestHarness : IDisposable
{
    // Holding the connection open is what keeps the in-memory database alive; SQLite
    // discards it the moment the last connection closes.
    private readonly SqliteConnection _connection;

    public AppDbContext Db { get; }
    public FakeClock Clock { get; }
    public IPasswordHasher Hasher { get; } = new BcryptPasswordHasher();

    /// <summary>
    /// Builds a fresh database per test, so tests are fully isolated and can run in
    /// parallel. Uses SQLite rather than EF's InMemory provider because SQLite is a real
    /// database engine — unique indexes and foreign keys are actually enforced, so the
    /// tests exercise the same constraints production does.
    /// </summary>
    /// <param name="now">Starting instant; defaults to a fixed date for repeatability.</param>
    public TestHarness(DateTime? now = null)
    {
        Clock = new FakeClock(now ?? new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc));

        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);
        // Builds the tables straight from the EF model (no migrations needed for a throwaway db).
        Db.Database.EnsureCreated();
    }

    // --- Arrange helpers ------------------------------------------------------
    // Small builders so each test reads as a few lines of setup rather than a wall of
    // object initialisers. Each saves immediately and returns the entity for its id.
    public Class AddClass(string name, string code)
    {
        var entity = new Class { Id = Guid.NewGuid(), Name = name, Code = code, CreatedAt = Clock.UtcNow, UpdatedAt = Clock.UtcNow };
        Db.Classes.Add(entity);
        Db.SaveChanges();
        return entity;
    }

    public Subject AddSubject(string name, string code, Guid classId)
    {
        var entity = new Subject { Id = Guid.NewGuid(), Name = name, Code = code, ClassId = classId, CreatedAt = Clock.UtcNow, UpdatedAt = Clock.UtcNow };
        Db.Subjects.Add(entity);
        Db.SaveChanges();
        return entity;
    }

    public User AddUser(UserRole role, string email, Guid? classId = null, bool isActive = true, string password = "Password@123")
    {
        var entity = new User
        {
            Id = Guid.NewGuid(),
            FullName = email.Split('@')[0],
            Email = email,
            PasswordHash = Hasher.Hash(password),
            Role = role,
            IsActive = isActive,
            ClassId = classId,
            CreatedAt = Clock.UtcNow,
            UpdatedAt = Clock.UtcNow
        };
        Db.Users.Add(entity);
        Db.SaveChanges();
        return entity;
    }

    public TeacherAssignment AllocateTeacher(Guid teacherId, Guid subjectId, Guid classId)
    {
        var entity = new TeacherAssignment { Id = Guid.NewGuid(), TeacherId = teacherId, SubjectId = subjectId, ClassId = classId, CreatedAt = Clock.UtcNow };
        Db.TeacherAssignments.Add(entity);
        Db.SaveChanges();
        return entity;
    }

    public Assignment AddAssignment(Guid classId, Guid subjectId, Guid teacherId, DateTime deadline,
        AssignmentStatus status = AssignmentStatus.Published, int maxMarks = 100, string title = "Sample Assignment")
    {
        var entity = new Assignment
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = "Description",
            Deadline = deadline,
            MaxMarks = maxMarks,
            Status = status,
            ClassId = classId,
            SubjectId = subjectId,
            CreatedByTeacherId = teacherId,
            CreatedAt = Clock.UtcNow,
            UpdatedAt = Clock.UtcNow
        };
        Db.Assignments.Add(entity);
        Db.SaveChanges();
        return entity;
    }

    /// <summary>Sets the edit-before-deadline toggle for tests that depend on it.</summary>
    public void SetEditSetting(bool allowed)
    {
        var setting = Db.AppSettings.FirstOrDefault(s => s.Key == AppSettingKeys.AllowSubmissionEditBeforeDeadline);
        if (setting is null)
        {
            setting = new AppSetting { Id = Guid.NewGuid(), Key = AppSettingKeys.AllowSubmissionEditBeforeDeadline };
            Db.AppSettings.Add(setting);
        }
        setting.Value = allowed ? "true" : "false";
        setting.UpdatedAt = Clock.UtcNow;
        Db.SaveChanges();
    }

    /// <summary>
    /// Called automatically at the end of each test by the "using var h = ..." pattern.
    /// Closing the connection destroys the in-memory database.
    /// </summary>
    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
