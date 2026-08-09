using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the TeacherAssignment (teaching allocation) entity to "teacher_assignments".
/// The unique composite index below is what makes the permission check both correct
/// and fast.
/// </summary>
public sealed class TeacherAssignmentConfiguration : IEntityTypeConfiguration<TeacherAssignment>
{
    public void Configure(EntityTypeBuilder<TeacherAssignment> builder)
    {
        builder.ToTable("teacher_assignments");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.CreatedAt).HasColumnType("timestamptz");

        // A teacher is allocated to a given subject/class combination at most once.
        builder.HasIndex(t => new { t.TeacherId, t.SubjectId, t.ClassId }).IsUnique();

        // Links to all three sides of the allocation; none of them may be deleted while it exists.
        builder.HasOne(t => t.Teacher)
            .WithMany()
            .HasForeignKey(t => t.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Subject)
            .WithMany()
            .HasForeignKey(t => t.SubjectId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Class)
            .WithMany()
            .HasForeignKey(t => t.ClassId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
