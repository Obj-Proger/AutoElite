namespace AutoElite.API.DemoData;

/// <summary>
/// The steps of the past of the demo school in the order they happened: each runs with the <see cref="DemoClock"/>
/// set to its moment, and a step may plan later steps, such as a lesson booked today and completed next week. Steps of
/// the same moment run in the order they were planned.
/// </summary>
/// <param name="clock">The clock the steps run by.</param>
internal sealed class DemoTimeline(DemoClock clock)
{
    private readonly PriorityQueue<Func<Task>, (DateTime At, long Order)> _steps = new();

    private long _planned;

    private DateTime _now = DateTime.MinValue;

    /// <summary>Plans a step at a moment, not before the step that runs now.</summary>
    /// <param name="at">The moment, in UTC.</param>
    /// <param name="step">The step.</param>
    public void At(DateTime at, Func<Task> step)
    {
        if (at < _now)
            throw new InvalidOperationException($"A demo step at {at:O} was planned from a later step at {_now:O}.");

        _steps.Enqueue(step, (at, _planned++));
    }

    /// <summary>Runs the planned steps, and those they plan, in the order of their moments.</summary>
    /// <returns>A task that completes when every step has run.</returns>
    public async Task RunAsync()
    {
        while (_steps.TryDequeue(out var step, out var key))
        {
            _now = key.At;
            clock.Set(key.At);
            await step();
        }
    }
}
