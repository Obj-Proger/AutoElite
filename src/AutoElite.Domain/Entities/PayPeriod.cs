using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A closed month of the pay with what everyone was due. It never changes: lessons corrected later make a difference in the
/// next open month.
/// </summary>
/// <remarks>Checking that the month before is closed too is up to the caller.</remarks>
public sealed class PayPeriod : AuditableEntity
{
    private readonly List<PayStatement> _statements = [];

    /// <summary>Gets the month, by its first day.</summary>
    public DateOnly Month { get; private set; }

    /// <summary>Gets the code of the currency of the amounts.</summary>
    public string Currency { get; private set; } = null!;

    /// <summary>Gets when the month was closed, in UTC.</summary>
    public DateTime ClosedAtUtc { get; private set; }

    /// <summary>Gets who closed it.</summary>
    public Guid ClosedByUserId { get; private set; }

    /// <summary>Gets what each staff member was due.</summary>
    public IReadOnlyList<PayStatement> Statements => _statements.AsReadOnly();

    private PayPeriod(Guid id, DateOnly month, Currency currency, Guid closedByUserId, DateTime utcNow) : base(id)
    {
        Month = month;
        Currency = currency.Code;
        ClosedByUserId = closedByUserId;
        ClosedAtUtc = utcNow;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PayPeriod()
    {
    }

    /// <summary>Closes a month.</summary>
    /// <param name="month">Any day of the month.</param>
    /// <param name="today">The current day; a month can be closed once it is over.</param>
    /// <param name="lines">The lines of the pay of each staff member.</param>
    /// <param name="currency">The currency of the amounts.</param>
    /// <param name="closedByUserId">Who closes it.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The closed month, or a failure if it is not over.</returns>
    public static Result<PayPeriod> Close(
        DateOnly month,
        DateOnly today,
        IReadOnlyDictionary<Guid, IReadOnlyList<PayLine>> lines,
        Currency currency,
        Guid closedByUserId,
        DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(currency);

        var first = new DateOnly(month.Year, month.Month, 1);
        if (today < first.AddMonths(1))
            return Result.Failure<PayPeriod>(DomainErrors.Pay.MonthNotOver);

        var period = new PayPeriod(Guid.CreateVersion7(), first, currency, closedByUserId, utcNow);
        period._statements.AddRange(lines.Where(pair => pair.Value.Count > 0).Select(pair => new PayStatement(pair.Key, pair.Value)));

        return period;
    }
}

/// <summary>What a staff member was due for a closed month.</summary>
public sealed class PayStatement : BaseEntity
{
    private readonly List<PayLine> _lines = [];

    /// <summary>Gets the identifier of the staff member.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Gets the lines.</summary>
    public IReadOnlyList<PayLine> Lines => _lines.AsReadOnly();

    internal PayStatement(Guid userId, IReadOnlyList<PayLine> lines) : base(Guid.CreateVersion7())
    {
        UserId = userId;
        _lines.AddRange(lines);
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PayStatement()
    {
    }
}
