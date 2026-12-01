using System.Globalization;

namespace PolarFocus;

internal enum TimerState { Ready, Running, Paused, Completed }

internal sealed class FocusTimer(Func<long> milliseconds, int minutes)
{
    public const int MinMinutes = 1;
    public const int MaxMinutes = 180;

    private long deadline;
    private long remaining = Duration(minutes);

    public TimerState State { get; private set; }
    public long TotalMilliseconds { get; private set; } = Duration(minutes);
    public long RemainingMilliseconds => State == TimerState.Running
        ? Math.Max(0, deadline - milliseconds())
        : remaining;

    public static bool IsValidDuration(int value) => value is >= MinMinutes and <= MaxMinutes;

    public static int? ParseDuration(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
        && IsValidDuration(value) ? value : null;

    public void Reset(int value)
    {
        remaining = TotalMilliseconds = Duration(value);
        State = TimerState.Ready;
    }

    public void Resume()
    {
        if (State is TimerState.Ready or TimerState.Paused)
        {
            deadline = milliseconds() + remaining;
            State = TimerState.Running;
        }
    }

    public void Pause()
    {
        if (State != TimerState.Running)
            return;

        var left = RemainingMilliseconds;
        if (left > 0)
        {
            remaining = left;
            State = TimerState.Paused;
        }
    }

    public bool TryComplete()
    {
        if (State != TimerState.Running || RemainingMilliseconds > 0)
            return false;

        remaining = 0;
        State = TimerState.Completed;
        return true;
    }

    private static long Duration(int value) => IsValidDuration(value)
        ? value * 60_000L
        : throw new ArgumentOutOfRangeException(nameof(value));
}
