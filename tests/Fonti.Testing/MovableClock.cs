namespace Fonti.Testing;

/// <summary>A clock that stands still until a test moves it, so that a test can state the exact time it expects.</summary>
public sealed class MovableClock : TimeProvider
{
    private DateTimeOffset now = new(2026, 12, 18, 15, 0, 0, TimeSpan.Zero);

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;


    /// <summary>Toronto, whatever the computer's own zone, so that a test gives the same result everywhere.</summary>
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.FindSystemTimeZoneById("America/Toronto");

    private readonly List<Timer> timers = [];

    /// <summary>Moves the time on, and fires every timer that falls due on the way, such as a Task.Delay on this clock.</summary>
    public void Advance(TimeSpan time)
    {
        var until = now + time;
        while (true)
        {
            Timer? next;
            lock (timers)
            {
                next = timers.Where(t => t.Due <= until).MinBy(t => t.Due);
                if (next is null)
                {
                    now = until;
                    return;
                }

                now = next.Due!.Value > now ? next.Due.Value : now;
            }

            next.Fire();
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new Timer(this, callback, state);
        timer.Change(dueTime, period);
        return timer;
    }

    public override DateTimeOffset GetUtcNow() => now;

    public override long GetTimestamp() => now.UtcTicks;

    /// <summary>A timer that fires only when the clock is moved past its time.</summary>
    private sealed class Timer(MovableClock clock, TimerCallback callback, object? state) : ITimer
    {
        private TimeSpan period = Timeout.InfiniteTimeSpan;

        public DateTimeOffset? Due { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (clock.timers)
            {
                this.period = period;
                clock.timers.Remove(this);
                Due = dueTime == Timeout.InfiniteTimeSpan ? null : clock.now + dueTime;
                if (Due is not null)
                {
                    clock.timers.Add(this);
                }
            }

            return true;
        }

        public void Fire()
        {
            lock (clock.timers)
            {
                clock.timers.Remove(this);
                Due = period > TimeSpan.Zero && period != Timeout.InfiniteTimeSpan ? Due + period : null;
                if (Due is not null)
                {
                    clock.timers.Add(this);
                }
            }

            callback(state);
        }

        public void Dispose()
        {
            lock (clock.timers)
            {
                clock.timers.Remove(this);
            }
        }

        public ValueTask DisposeAsync()
        {
            Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
