using AutoElite.Application.Contracts;
using AutoElite.Application.Leads;

namespace AutoElite.Application.Users.GetUserHandover;

/// <summary>Loads the user in the caller's reach and counts the contracts and leads to hand over.</summary>
internal sealed class GetUserHandoverQueryHandler(
    ManagedUsers managedUsers,
    IContractRepository contractRepository,
    ILeadRepository leadRepository) : IQueryHandler<GetUserHandoverQuery, UserHandover>
{
    /// <inheritdoc />
    public async Task<Result<UserHandover>> Handle(GetUserHandoverQuery query, CancellationToken cancellationToken)
    {
        var managedResult = await managedUsers.LoadAsync(query.UserId, cancellationToken);
        if (managedResult.IsFailure)
            return Result.Failure<UserHandover>(managedResult.Error);

        var contracts = await contractRepository.GetActiveCuratedByAsync(query.UserId, cancellationToken);
        var leads = await leadRepository.GetOpenOfManagerAsync(query.UserId, cancellationToken);

        return new UserHandover(contracts.Count, leads.Count);
    }
}
