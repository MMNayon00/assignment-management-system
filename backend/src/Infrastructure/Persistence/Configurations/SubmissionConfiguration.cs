using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Maps the Submission entity to the "submissions" table.</summary>
public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("submissions");
        builder.HasKey(s => s.Id);

        // Answers are unbounded; the optional URL and feedback are capped.
        builder.Property(s => s.AnswerText).IsRequired();
        builder.Property(s => s.FileUrl).HasMaxLength(500);
        builder.Property(s => s.Feedback).HasMaxLength(2000);
        builder.Property(s => s.Status).HasConversion<int>();
        builder.Property(s => s.SubmittedAt).HasColumnType("timestamptz");
        builder.Property(s => s.CreatedAt).HasColumnType("timestamptz");
        builder.Property(s => s.UpdatedAt).HasColumnType("timestamptz");

        // Rule 2 enforced at the database level: one submission per (assignment, student).
        builder.HasIndex(s => new { s.AssignmentId, s.StudentId }).IsUnique();

        // The link to the author. The link back to the assignment is declared from the
        // assignment side, in AssignmentConfiguration.
        builder.HasOne(s => s.Student)
            .WithMany()
            .HasForeignKey(s => s.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
