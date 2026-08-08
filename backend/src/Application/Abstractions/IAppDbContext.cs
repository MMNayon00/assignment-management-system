using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Abstractions;

/// <summary>
/// Persistence surface the Application layer depends on. Infrastructure's EF Core
/// context implements it, which keeps services free of a hard dependency on the
/// concrete DbContext and lets tests supply a SQLite-backed implementation.
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Class> Classes { get; }
    DbSet<Subject> Subjects { get; }
    DbSet<TeacherAssignment> TeacherAssignments { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<Submission> Submissions { get; }
    DbSet<AppSetting> AppSettings { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
