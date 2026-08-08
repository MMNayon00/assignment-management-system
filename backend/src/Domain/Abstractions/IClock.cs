namespace Domain.Abstractions;

/// <summary>
/// Wraps the system clock so deadline and late-submission logic can be driven
/// deterministically from tests instead of depending on the wall clock.
/// </summary>
public interface IClock
{
    DateTime UtcNow { get; }
}
