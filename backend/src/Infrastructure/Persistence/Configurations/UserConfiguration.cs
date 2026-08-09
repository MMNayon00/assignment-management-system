using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>Maps the User entity to the "users" table.</summary>
public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FullName).IsRequired().HasMaxLength(120);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(200);
        builder.Property(u => u.PasswordHash).IsRequired();
        // Stores the enum as its integer value (Admin = 1, ...). This is why the numbers in
        // the enum must never be reordered.
        builder.Property(u => u.Role).HasConversion<int>();
        builder.Property(u => u.CreatedAt).HasColumnType("timestamptz");
        builder.Property(u => u.UpdatedAt).HasColumnType("timestamptz");

        // One account per email address — enforced by the database, and the index login relies on.
        builder.HasIndex(u => u.Email).IsUnique();

        // A student belongs to one class; a class has many students. Restrict means the
        // database refuses to delete a class that still has students, instead of quietly
        // deleting them too.
        builder.HasOne(u => u.Class)
            .WithMany(c => c.Students)
            .HasForeignKey(u => u.ClassId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
