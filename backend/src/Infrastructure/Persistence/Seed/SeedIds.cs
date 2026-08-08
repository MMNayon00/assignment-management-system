namespace Infrastructure.Persistence.Seed;

/// <summary>
/// Fixed identifiers for seeded rows so seeding stays idempotent and the demo data is
/// stable across restarts (and referenceable from docs/schema.sql).
/// </summary>
internal static class SeedIds
{
    public static readonly Guid Grade9 = new("11111111-1111-1111-1111-000000000001");
    public static readonly Guid Grade10 = new("11111111-1111-1111-1111-000000000002");

    public static readonly Guid MathG9 = new("22222222-2222-2222-2222-000000000001");
    public static readonly Guid PhysicsG9 = new("22222222-2222-2222-2222-000000000002");
    public static readonly Guid MathG10 = new("22222222-2222-2222-2222-000000000003");

    public static readonly Guid Admin = new("33333333-3333-3333-3333-000000000001");
    public static readonly Guid Teacher1 = new("33333333-3333-3333-3333-000000000002");
    public static readonly Guid Teacher2 = new("33333333-3333-3333-3333-000000000003");
    public static readonly Guid Student1 = new("33333333-3333-3333-3333-000000000004");
    public static readonly Guid Student2 = new("33333333-3333-3333-3333-000000000005");
    public static readonly Guid Student3 = new("33333333-3333-3333-3333-000000000006");
    public static readonly Guid Student4 = new("33333333-3333-3333-3333-000000000007");

    public static readonly Guid AssignmentMathOpen = new("44444444-4444-4444-4444-000000000001");
    public static readonly Guid AssignmentPhysicsOpen = new("44444444-4444-4444-4444-000000000002");
    public static readonly Guid AssignmentMathG10Open = new("44444444-4444-4444-4444-000000000003");
    public static readonly Guid AssignmentDraft = new("44444444-4444-4444-4444-000000000004");
    public static readonly Guid AssignmentPastDeadline = new("44444444-4444-4444-4444-000000000005");

    public static readonly Guid SubmissionGraded = new("55555555-5555-5555-5555-000000000001");
    public static readonly Guid SubmissionPending = new("55555555-5555-5555-5555-000000000002");
    public static readonly Guid SubmissionLate = new("55555555-5555-5555-5555-000000000003");
}
