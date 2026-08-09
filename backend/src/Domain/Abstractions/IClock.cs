namespace Domain.Abstractions;

/// <summary>
/// Wraps the system clock so deadline and late-submission logic can be driven
/// deterministically from tests instead of depending on the wall clock.
///
/// Production binds this to SystemClock (real DateTime.UtcNow); unit tests bind it
/// to FakeClock, which lets a test say "pretend it is one hour after the deadline"
/// and assert that IsLate comes out true.
/// </summary>
public interface IClock
{
    /// <summary>Current instant in UTC. Everything in this codebase stores UTC.</summary>
    DateTime UtcNow { get; }
}
