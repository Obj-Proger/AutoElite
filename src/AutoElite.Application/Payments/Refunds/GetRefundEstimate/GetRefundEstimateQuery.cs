using AutoElite.Application.Contracts;
using AutoElite.Domain.Policies;

namespace AutoElite.Application.Payments.Refunds.GetRefundEstimate;

/// <summary>Estimates what to return to the customer of a contract, for the refund dialog.</summary>
/// <param name="ContractId">The contract.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
[RequirePermission(Permission.RefundPayments)]
public sealed record GetRefundEstimateQuery(Guid ContractId) : IQuery<RefundEstimateDetails>;

/// <summary>Builds the estimate from the contract, its course, its groups' lessons and its payments.</summary>
internal sealed class GetRefundEstimateQueryHandler(
    ContractAccess contractAccess,
    IRepository<Course> courseRepository,
    IRefundQueries refundQueries,
    ContractRefunds contractRefunds) : IQueryHandler<GetRefundEstimateQuery, RefundEstimateDetails>
{
    /// <inheritdoc />
    public async Task<Result<RefundEstimateDetails>> Handle(GetRefundEstimateQuery query, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(query.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure<RefundEstimateDetails>(contractResult.Error);

        var contract = contractResult.Value;
        var course = await courseRepository.GetByIdAsync(contract.CourseId, cancellationToken);
        var planned = await refundQueries.CountPlannedTheoryLessonsAsync(contract.Id, cancellationToken);
        var payments = await contractRefunds.RefundableAsync(contract.Id, cancellationToken);

        var estimate = RefundEstimator.Estimate(contract, contract.AttendedTheoryLessons, planned, course?.PracticeHours ?? 0);
        var refundable = payments.Sum(payment => payment.RefundableAmount.Amount);

        return new RefundEstimateDetails(
            contract.Id,
            contract.Price.Currency.Code,
            estimate.Paid.Amount,
            Part(estimate.Theory),
            Part(estimate.Practice),
            estimate.ServicesProvided.Amount,
            Math.Min(estimate.Refundable.Amount, refundable),
            refundable,
            contract.Status == ContractStatus.Active,
            [.. payments.Select(payment => new RefundablePaymentDetails(
                payment.Id,
                payment.ConfirmedAtUtc,
                payment.Method,
                payment.Provider,
                payment.Amount.Amount,
                payment.RefundableAmount.Amount))]);
    }

    private static RefundEstimatePartDetails Part(RefundEstimatePart part) =>
        new(part.Price.Amount, part.Done, part.Total, part.Used.Amount);
}
