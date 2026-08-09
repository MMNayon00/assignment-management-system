using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps the Class entity to the "classes" table.
///
/// These configuration classes are the "fluent API" alternative to sprinkling
/// attributes over the entities — it keeps the Domain layer as plain C# with no
/// database concerns in it. AppDbContext.OnModelCreating picks them all up
/// automatically.
/// </summary>
public sealed class ClassConfiguration : IEntityTypeConfiguration<Class>
{
    public void Configure(EntityTypeBuilder<Class> builder)
    {
        // Table name and primary key.
        builder.ToTable("classes");
        builder.HasKey(c => c.Id);

        // NOT NULL and column widths. These mirror the length rules in the validators,
        // so bad input is caught with a friendly 422 before it ever reaches the database.
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Code).IsRequired().HasMaxLength(20);
        // timestamptz = timestamp with time zone. Used for every date in the schema so
        // everything is stored and compared unambiguously in UTC.
        builder.Property(c => c.CreatedAt).HasColumnType("timestamptz");
        builder.Property(c => c.UpdatedAt).HasColumnType("timestamptz");

        // Enforces class-code uniqueness in the database itself — the last line of defence
        // behind the service-level check, and it also makes lookups by code fast.
        builder.HasIndex(c => c.Code).IsUnique();
    }
}
