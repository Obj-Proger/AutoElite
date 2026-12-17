using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A template of a payment schedule from the school's catalog, such as «100% at once», «50 / 50» or «In 3 parts»: how
/// the price of a new contract is spread over parts and dates. The manager picks a template, sees the parts it gives
/// and may change them before the contract is drawn up.
/// </summary>
/// <remarks>
/// A built-in template is named by the translation of its code until the school renames it, as the items of the school
/// lists are. Contracts keep the parts they got, not the template, so a template can be changed or hidden at any time.
/// </remarks>
public sealed class PaymentScheduleTemplate : AuditableEntity
{
    /// <summary>The longest name.</summary>
    public const int MaxNameLength = 100;

    /// <summary>The longest code of a built-in template.</summary>
    public const int MaxCodeLength = 64;

    /// <summary>The most parts a template or a contract schedule can have.</summary>
    public const int MaxParts = 60;

    private readonly List<SchedulePart> _parts = [];

    /// <summary>Gets the code of a built-in template, or <see langword="null"/> for one the school added.</summary>
    public string? Code { get; private set; }

    /// <summary>Gets the name the school gave, or <see langword="null"/> for a built-in template that keeps its
    /// translated name.</summary>
    public string? CustomName { get; private set; }

    /// <summary>Gets how the template spreads the price.</summary>
    public ScheduleTemplateKind Kind { get; private set; }

    /// <summary>Gets the parts of a <see cref="ScheduleTemplateKind.Parts"/> template, in the order they are due; empty
    /// for a monthly one. Their shares add up to 100%.</summary>
    public IReadOnlyList<SchedulePart> Parts => _parts.AsReadOnly();

    /// <summary>Gets the position of the template in the catalog; lower comes first.</summary>
    public int SortOrder { get; private set; }

    /// <summary>Gets a value indicating whether the template is no longer offered.</summary>
    public bool IsHidden { get; private set; }

    /// <summary>Gets a value indicating whether the template is one every school starts with.</summary>
    public bool IsBuiltIn => Code is not null;

    private PaymentScheduleTemplate(Guid id, string? code, string? customName, int sortOrder, bool isHidden) : base(id)
    {
        Code = code;
        CustomName = customName;
        SortOrder = sortOrder;
        IsHidden = isHidden;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private PaymentScheduleTemplate()
    {
    }

    /// <summary>Creates a built-in template; the database migration creates the same rows for every school.</summary>
    /// <param name="builtIn">The built-in template.</param>
    public static PaymentScheduleTemplate FromBuiltIn(BuiltInScheduleTemplate builtIn)
    {
        ArgumentNullException.ThrowIfNull(builtIn);

        var template = new PaymentScheduleTemplate(builtIn.Id, builtIn.Code, null, builtIn.SortOrder, builtIn.IsHidden);
        template.Reshape(builtIn.Kind, builtIn.Parts);

        return template;
    }

    /// <summary>Adds a template in the school's own words.</summary>
    /// <param name="name">The name. Required.</param>
    /// <param name="kind">How the template spreads the price.</param>
    /// <param name="parts">The parts of a <see cref="ScheduleTemplateKind.Parts"/> template; ignored for a monthly one.</param>
    /// <param name="sortOrder">The position in the catalog, usually after the last template.</param>
    /// <returns>The template, or the first validation failure encountered.</returns>
    public static Result<PaymentScheduleTemplate> Create(
        string? name, ScheduleTemplateKind kind, IReadOnlyList<SchedulePart> parts, int sortOrder)
    {
        var nameResult = Guard.RequiredText(
            name, MaxNameLength, DomainErrors.PaymentScheduleTemplate.NameEmpty, DomainErrors.PaymentScheduleTemplate.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure<PaymentScheduleTemplate>(nameResult.Error);

        var template = new PaymentScheduleTemplate(Guid.CreateVersion7(), null, nameResult.Value, sortOrder, isHidden: false);
        var shapeResult = template.Reshape(kind, parts);

        return shapeResult.IsFailure ? Result.Failure<PaymentScheduleTemplate>(shapeResult.Error) : template;
    }

    /// <summary>
    /// Renames the template. A built-in template given no name returns to its translated name; a template the school
    /// added needs one.
    /// </summary>
    /// <param name="name">The new name.</param>
    /// <returns>Success, or a failure if the name is too long, or empty for a template the school added.</returns>
    public Result Rename(string? name)
    {
        if (IsBuiltIn && string.IsNullOrWhiteSpace(name))
        {
            CustomName = null;
            return Result.Success();
        }

        var nameResult = Guard.RequiredText(
            name, MaxNameLength, DomainErrors.PaymentScheduleTemplate.NameEmpty, DomainErrors.PaymentScheduleTemplate.NameTooLong);
        if (nameResult.IsFailure)
            return Result.Failure(nameResult.Error);

        CustomName = nameResult.Value;

        return Result.Success();
    }

    /// <summary>Changes how the template spreads the price.</summary>
    /// <param name="kind">How the template spreads the price.</param>
    /// <param name="parts">
    /// The parts of a <see cref="ScheduleTemplateKind.Parts"/> template, from 1 to <see cref="MaxParts"/>, in the order
    /// they are due, with shares adding up to 100%; ignored for a monthly template.
    /// </param>
    /// <returns>Success, or a failure if the kind is not defined or the parts do not make a schedule.</returns>
    public Result Reshape(ScheduleTemplateKind kind, IReadOnlyList<SchedulePart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        var kindResult = Guard.DefinedEnum(kind, DomainErrors.PaymentScheduleTemplate.KindNotDefined);
        if (kindResult.IsFailure)
            return Result.Failure(kindResult.Error);

        if (kind == ScheduleTemplateKind.Parts)
        {
            if (parts.Count is 0 or > MaxParts)
                return Result.Failure(DomainErrors.PaymentScheduleTemplate.PartCountOutOfRange);

            if (parts.Sum(part => part.SharePercent) != 100m)
                return Result.Failure(DomainErrors.PaymentScheduleTemplate.SharesNotWhole);

            var dueOffsets = parts.Select(part => part.DueFrom(DateOnly.MinValue)).ToList();
            if (dueOffsets.Zip(dueOffsets.Skip(1)).Any(pair => pair.Second <= pair.First))
                return Result.Failure(DomainErrors.PaymentScheduleTemplate.PartsOutOfOrder);
        }

        Kind = kind;
        _parts.Clear();
        if (kind == ScheduleTemplateKind.Parts)
            _parts.AddRange(parts);

        return Result.Success();
    }

    /// <summary>Stops offering the template.</summary>
    public void Hide() => IsHidden = true;

    /// <summary>Offers the template again.</summary>
    public void Show() => IsHidden = false;

    /// <summary>Moves the template to a position in the catalog.</summary>
    /// <param name="sortOrder">The new position; lower comes first.</param>
    public void MoveTo(int sortOrder) => SortOrder = sortOrder;

    /// <summary>
    /// Spreads a price over the parts of the template for a contract with the given dates. Amounts are rounded to the
    /// minor unit of the currency, the last part takes what rounding leaves, and no part is due after the end of
    /// training. Parts that would come to nothing are left out.
    /// </summary>
    /// <param name="total">The price of the contract, greater than zero.</param>
    /// <param name="start">The first day of training.</param>
    /// <param name="end">The planned last day of training, later than the start.</param>
    /// <returns>The planned parts, in the order they are due; at least one.</returns>
    public IReadOnlyList<PlannedInstallment> Plan(Money total, DateOnly start, DateOnly end)
    {
        ArgumentNullException.ThrowIfNull(total);

        var shares = Kind == ScheduleTemplateKind.Monthly
            ? MonthlyShares(start, end)
            : _parts.Select(part => (part.SharePercent, Due: part.DueFrom(start))).ToList();

        var decimals = total.Currency.MinorUnits;
        var planned = new List<PlannedInstallment>(shares.Count);
        var left = total.Amount;
        for (var index = 0; index < shares.Count; index++)
        {
            var (share, due) = shares[index];
            var amount = index == shares.Count - 1
                ? left
                : decimal.Round(total.Amount * share / 100m, decimals, MidpointRounding.AwayFromZero);
            amount = Math.Min(amount, left);
            left -= amount;
            if (amount > 0m)
                planned.Add(new PlannedInstallment(due > end ? end : due, Money.Create(amount, total.Currency).Value));
        }

        return MergeSameDays(planned);
    }

    private static List<(decimal Share, DateOnly Due)> MonthlyShares(DateOnly start, DateOnly end)
    {
        // A part at the start of each month of training that begins before its last day.
        var count = 1;
        while (count < MaxParts && start.AddMonths(count) < end)
            count++;

        var share = 100m / count;

        return Enumerable.Range(0, count).Select(month => (share, start.AddMonths(month))).ToList();
    }

    // Parts moved to the end of training may meet there; a schedule has one part a day.
    private static List<PlannedInstallment> MergeSameDays(List<PlannedInstallment> planned) =>
        planned
            .GroupBy(part => part.DueDate)
            .Select(day => new PlannedInstallment(day.Key, day.Skip(1).Aggregate(day.First().Amount, (sum, part) => sum + part.Amount)))
            .OrderBy(part => part.DueDate)
            .ToList();
}

/// <summary>A part of a payment schedule as planned: when it is due and how much.</summary>
/// <param name="DueDate">The last day to pay the part.</param>
/// <param name="Amount">The amount of the part.</param>
public sealed record PlannedInstallment(DateOnly DueDate, Money Amount);

/// <summary>A built-in payment schedule template.</summary>
/// <param name="Id">The fixed identifier.</param>
/// <param name="Code">The code its translated name is found by.</param>
/// <param name="Kind">How the template spreads the price.</param>
/// <param name="Parts">The parts of a template of the kind <see cref="ScheduleTemplateKind.Parts"/>.</param>
/// <param name="SortOrder">The initial position, from 1.</param>
/// <param name="IsHidden">Whether the template starts hidden.</param>
public sealed record BuiltInScheduleTemplate(
    Guid Id, string Code, ScheduleTemplateKind Kind, IReadOnlyList<SchedulePart> Parts, int SortOrder, bool IsHidden = false);

/// <summary>
/// The payment schedule templates every school starts with. Their identifiers are fixed, so that the database
/// migration, the code and the demo data refer to the same rows.
/// </summary>
public static class BuiltInScheduleTemplates
{
    /// <summary>The whole price when the contract is drawn up.</summary>
    public static readonly BuiltInScheduleTemplate AtOnce = new(
        new Guid("0193c0de-0003-7000-8000-000000000001"), "AtOnce", ScheduleTemplateKind.Parts, [Part(100m, 0, 0)], 1);

    /// <summary>Half when the contract is drawn up, half in 30 days.</summary>
    public static readonly BuiltInScheduleTemplate Halves = new(
        new Guid("0193c0de-0003-7000-8000-000000000002"), "Halves", ScheduleTemplateKind.Parts,
        [Part(50m, 0, 0), Part(50m, 0, 30)], 2);

    /// <summary>40% when the contract is drawn up, then 30% in one month and 30% in two.</summary>
    public static readonly BuiltInScheduleTemplate ThreeParts = new(
        new Guid("0193c0de-0003-7000-8000-000000000003"), "ThreeParts", ScheduleTemplateKind.Parts,
        [Part(40m, 0, 0), Part(30m, 1, 0), Part(30m, 2, 0)], 3);

    /// <summary>Equal parts every month until the end of training; hidden until the school offers it.</summary>
    public static readonly BuiltInScheduleTemplate Monthly = new(
        new Guid("0193c0de-0003-7000-8000-000000000004"), "Monthly", ScheduleTemplateKind.Monthly, [], 4, IsHidden: true);

    /// <summary>Gets every built-in template in its initial order.</summary>
    public static IReadOnlyList<BuiltInScheduleTemplate> All { get; } = [AtOnce, Halves, ThreeParts, Monthly];

    private static SchedulePart Part(decimal share, int months, int days) => SchedulePart.Create(share, months, days).Value;
}
