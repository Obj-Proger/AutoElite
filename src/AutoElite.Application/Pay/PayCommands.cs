using AutoElite.Application.Settings;
using AutoElite.Application.Staff;

namespace AutoElite.Application.Pay;

/// <summary>
/// Sets what a staff member is paid from a day on; a rate that already starts on the day is changed. Closed months are not
/// touched.
/// </summary>
/// <param name="UserId">The staff member.</param>
/// <param name="StartsOn">The first day.</param>
/// <param name="Terms">The rates in the currency of the school.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetPayRateCommand(Guid UserId, DateOnly StartsOn, PayTerms Terms) : ICommand;

/// <summary>Handles <see cref="SetPayRateCommand"/>.</summary>
internal sealed class SetPayRateCommandHandler(StaffAccess access, IPayRateRepository rates, PayRoll payRoll)
    : ICommandHandler<SetPayRateCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetPayRateCommand command, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(command.UserId, cancellationToken);
        if (userResult.IsFailure)
            return userResult;

        var openResult = await payRoll.CheckOpenAsync(command.StartsOn, cancellationToken);
        if (openResult.IsFailure)
            return openResult;

        var same = (await rates.GetOfUserAsync(command.UserId, cancellationToken))
            .FirstOrDefault(rate => rate.StartsOn == command.StartsOn);
        if (same is not null)
            return same.Change(command.Terms);

        var rateResult = PayRate.Set(command.UserId, command.StartsOn, command.Terms);
        if (rateResult.IsSuccess)
            rates.Add(rateResult.Value);

        return rateResult;
    }
}

/// <summary>Deletes a rate that starts in a month that is not closed; the one before it is in force again.</summary>
/// <param name="RateId">The rate.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeletePayRateCommand(Guid RateId) : ICommand;

/// <summary>Handles <see cref="DeletePayRateCommand"/>.</summary>
internal sealed class DeletePayRateCommandHandler(IPayRateRepository rates, PayRoll payRoll) : ICommandHandler<DeletePayRateCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeletePayRateCommand command, CancellationToken cancellationToken)
    {
        if (await rates.GetByIdAsync(command.RateId, cancellationToken) is not { } rate)
            return Result.Failure(ApplicationErrors.NotFound<PayRate>());

        var openResult = await payRoll.CheckOpenAsync(rate.StartsOn, cancellationToken);
        if (openResult.IsSuccess)
            rates.Remove(rate);

        return openResult;
    }
}

/// <summary>Adds an amount to the pay of a staff member for an open month, or deducts one.</summary>
/// <param name="UserId">The staff member.</param>
/// <param name="Month">Any day of the month.</param>
/// <param name="Amount">The amount; a deduction is below zero.</param>
/// <param name="Reason">The reason, shown to the staff member.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record AddPayAdjustmentCommand(Guid UserId, DateOnly Month, decimal Amount, string Reason) : ICommand<Guid>;

/// <summary>Handles <see cref="AddPayAdjustmentCommand"/>.</summary>
internal sealed class AddPayAdjustmentCommandHandler(
    StaffAccess access, IPayAdjustmentRepository adjustments, PayRoll payRoll, ICurrentUser currentUser)
    : ICommandHandler<AddPayAdjustmentCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddPayAdjustmentCommand command, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(command.UserId, cancellationToken);
        if (userResult.IsFailure)
            return Result.Failure<Guid>(userResult.Error);

        var openResult = await payRoll.CheckOpenAsync(command.Month, cancellationToken);
        if (openResult.IsFailure)
            return Result.Failure<Guid>(openResult.Error);

        var adjustmentResult = PayAdjustment.Enter(
            command.UserId, command.Month, command.Amount, command.Reason, currentUser.GetRequiredUserId());
        if (adjustmentResult.IsFailure)
            return Result.Failure<Guid>(adjustmentResult.Error);

        adjustments.Add(adjustmentResult.Value);

        return adjustmentResult.Value.Id;
    }
}

/// <summary>Deletes an adjustment of an open month.</summary>
/// <param name="AdjustmentId">The adjustment.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record DeletePayAdjustmentCommand(Guid AdjustmentId) : ICommand;

/// <summary>Handles <see cref="DeletePayAdjustmentCommand"/>.</summary>
internal sealed class DeletePayAdjustmentCommandHandler(IPayAdjustmentRepository adjustments, PayRoll payRoll)
    : ICommandHandler<DeletePayAdjustmentCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(DeletePayAdjustmentCommand command, CancellationToken cancellationToken)
    {
        if (await adjustments.GetByIdAsync(command.AdjustmentId, cancellationToken) is not { } adjustment)
            return Result.Failure(ApplicationErrors.NotFound<PayAdjustment>());

        var openResult = await payRoll.CheckOpenAsync(adjustment.Month, cancellationToken);
        if (openResult.IsSuccess)
            adjustments.Remove(adjustment);

        return openResult;
    }
}

/// <summary>
/// Closes a month that is over: its pay does not change any more. Months are closed one after another; the first may be any.
/// </summary>
/// <param name="Month">Any day of the month.</param>
/// <param name="WithUnmarked">
/// Whether to close it although some lessons are not marked; once marked, they are paid in the next open month.
/// </param>
[RequireRoles(UserRole.Administrator)]
public sealed record ClosePayMonthCommand(DateOnly Month, bool WithUnmarked = false) : ICommand;

/// <summary>Handles <see cref="ClosePayMonthCommand"/>.</summary>
internal sealed class ClosePayMonthCommandHandler(
    IPayPeriodRepository periods,
    PayRoll payRoll,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<ClosePayMonthCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(ClosePayMonthCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (!settings.CountsPay)
            return Result.Failure(ApplicationErrors.Pay.PayNotCounted);

        var month = PayRoll.MonthOf(command.Month);
        var last = await periods.GetLastMonthAsync(cancellationToken);
        if (month <= last)
            return Result.Failure(ApplicationErrors.Pay.MonthClosed);

        if (last is { } closed && month != closed.AddMonths(1))
            return Result.Failure(ApplicationErrors.Pay.NotNextMonth);

        var pay = await payRoll.GetAsync(month, cancellationToken);
        var periodResult = PayPeriod.Close(
            month, await payRoll.TodayAsync(cancellationToken), pay.Lines, settings.DefaultCurrency, currentUser.GetRequiredUserId(),
            timeProvider.GetUtcNow().UtcDateTime);
        if (periodResult.IsFailure)
            return periodResult;

        if (pay.Unmarked.Count > 0 && !command.WithUnmarked)
            return Result.Failure(ApplicationErrors.Pay.UnmarkedLessons);

        periods.Add(periodResult.Value);

        return Result.Success();
    }
}
