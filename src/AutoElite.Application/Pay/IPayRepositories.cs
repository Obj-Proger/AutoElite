namespace AutoElite.Application.Pay;

/// <summary>Loads, adds and removes the rates of the staff.</summary>
public interface IPayRateRepository : IRepository<PayRate>
{
    /// <summary>Loads every rate of a staff member.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PayRate>> GetOfUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Removes a rate; it is deleted on the next save.</summary>
    /// <param name="rate">The rate.</param>
    void Remove(PayRate rate);
}

/// <summary>Loads, adds and removes the additions and deductions.</summary>
public interface IPayAdjustmentRepository : IRepository<PayAdjustment>
{
    /// <summary>Removes an adjustment; it is deleted on the next save.</summary>
    /// <param name="adjustment">The adjustment.</param>
    void Remove(PayAdjustment adjustment);
}

/// <summary>Loads and adds the closed months.</summary>
public interface IPayPeriodRepository : IRepository<PayPeriod>
{
    /// <summary>Gets the last closed month, by its first day.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The month, or <see langword="null"/> if none has been closed.</returns>
    Task<DateOnly?> GetLastMonthAsync(CancellationToken cancellationToken = default);
}

/// <summary>Reads the work and the pay for queries and for the close of a month.</summary>
public interface IPayQueries
{
    /// <summary>Reads the lessons that count for the pay, the earliest first.</summary>
    /// <param name="startUtc">Only lessons that start at this time or later.</param>
    /// <param name="endUtc">Only lessons that start before this time.</param>
    /// <param name="userId">Only lessons of this staff member; everyone's when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<WorkRow>> GetWorkAsync(
        DateTime startUtc, DateTime endUtc, Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>Counts the lessons that are over and not marked, by the staff member who has to mark them.</summary>
    /// <param name="startUtc">Only lessons that start at this time or later.</param>
    /// <param name="endUtc">Only lessons that end before this time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyDictionary<Guid, int>> CountUnmarkedAsync(
        DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken = default);

    /// <summary>Reads the rates, the latest first.</summary>
    /// <param name="userId">Only rates of this staff member; everyone's when not given.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PayRate>> GetRatesAsync(Guid? userId, CancellationToken cancellationToken = default);

    /// <summary>Reads the adjustments of a month in the order they were entered.</summary>
    /// <param name="month">The first day of the month.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PayAdjustment>> GetAdjustmentsAsync(DateOnly month, CancellationToken cancellationToken = default);

    /// <summary>Reads the closed months with their statements, the earliest first.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<PayPeriod>> GetPeriodsAsync(CancellationToken cancellationToken = default);
}

/// <summary>A lesson that counts for the pay.</summary>
/// <param name="UserId">The staff member.</param>
/// <param name="Kind">Driving, theory or burnt hours.</param>
/// <param name="StartUtc">When it started.</param>
/// <param name="Hours">The hours; academic ones for theory.</param>
/// <param name="Subject">The student of a driving lesson or the group of a theory lesson.</param>
public sealed record WorkRow(Guid UserId, PayLineKind Kind, DateTime StartUtc, decimal Hours, string Subject);
