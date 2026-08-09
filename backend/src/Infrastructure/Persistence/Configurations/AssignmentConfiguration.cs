using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the Assignment entity to the "assignments" table. This is the most connected
/// entity in the schema — three incoming references plus its submissions.
/// </summary>
public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("assignments");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Title).IsRequired().HasMaxLength(160);
        // No length cap: assignment text can be as long as the teacher needs.
        builder.Property(a => a.Description).IsRequired();
        builder.Property(a => a.Deadline).HasColumnType("timestamptz");
        builder.Property(a => a.Status).HasConversion<int>();
        builder.Property(a => a.CreatedAt).HasColumnType("timestamptz");
        builder.Property(a => a.UpdatedAt).HasColumnType("timestamptz");

        // Composite (non-unique) index on the pair that nearly every query filters by —
        // listing a class's assignments, and checking a teacher's allocation.
        builder.HasIndex(a => new { a.ClassId, a.SubjectId });

        // The three "who/what this belongs to" links. All Restrict: a class, subject or
        // teacher that is still referenced by an assignment cannot be deleted.
        builder.HasOne(a => a.Class)
            .WithMany()
            .HasForeignKey(a => a.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Subject)
            .WithMany()
            .HasForeignKey(a => a.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.CreatedByTeacher)
            .WithMany()
            .HasForeignKey(a => a.CreatedByTeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        // One assignment, many submissions. Restrict here backs up the service rule that
        // an assignment with student work cannot be deleted.
        builder.HasMany(a => a.Submissions)
            .WithOne(s => s.Assignment)
            .HasForeignKey(s => s.AssignmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
