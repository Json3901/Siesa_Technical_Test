namespace Siesa.Business.Application.UnitTests;

/// <summary>Deterministic clock for handlers that stamp dates.</summary>
public sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    public FixedClock() : this(Now) { }

    public override DateTimeOffset GetUtcNow() => now;
}
