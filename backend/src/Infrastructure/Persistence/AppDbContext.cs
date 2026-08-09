using Application.Abstractions;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence;

/// <summary>
/// The EF Core database context — the bridge between the C# entities and the
/// PostgreSQL tables.
///
/// It implements IAppDbContext so the Application layer can use it without
/// referencing EF's concrete type. It is also the unit of work: changes made to
/// tracked entities are batched and written together on SaveChangesAsync.
/// </summary>
public sealed class AppDbContext : DbContext, IAppDbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // One DbSet per table. Think of each as "the collection of all rows" — LINQ
    // written against it is translated into SQL rather than executed in memory.
    public DbSet<User> Users => Set<User>();
    public DbSet<Class> Classes => Set<Class>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<TeacherAssignment> TeacherAssignments => Set<TeacherAssignment>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Submission> Submissions => Set<Submission>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    /// <summary>
    /// Where the table/column mapping is defined. Rather than configuring inline, this
    /// scans the assembly and applies every IEntityTypeConfiguration it finds (the
    /// classes in Persistence/Configurations), so each entity's mapping lives in its
    /// own file and new ones need no registration here.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
