using Domain.Abstractions;

namespace Infrastructure.Time;

/// <summary>
/// The real clock — the production implementation of IClock. Trivial by design:
/// its only job is to be the one place the wall clock is read, so everything else
/// can be tested with a fake.
/// </summary>
public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
