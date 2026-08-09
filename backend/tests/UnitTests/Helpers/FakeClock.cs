using Domain.Abstractions;

namespace UnitTests.Helpers;

/// <summary>
/// A clock the test controls. Swapping this in for SystemClock is what makes
/// deadline behaviour testable: a test can simply declare that it is now three days
/// after the deadline, with no waiting and no flakiness.
/// </summary>
public sealed class FakeClock : IClock
{
    public FakeClock(DateTime utcNow)
    {
        // Force the Utc kind so comparisons behave exactly as they do in production.
        UtcNow = DateTime.SpecifyKind(utcNow, DateTimeKind.Utc);
    }

    // Settable, unlike the real clock — that is the whole point.
    public DateTime UtcNow { get; set; }

    /// <summary>Jumps time forward, e.g. Advance(TimeSpan.FromDays(2)) to step past a deadline.</summary>
    public void Advance(TimeSpan by) => UtcNow = UtcNow.Add(by);
}
