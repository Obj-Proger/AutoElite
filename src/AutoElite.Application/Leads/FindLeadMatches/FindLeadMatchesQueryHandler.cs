namespace AutoElite.Application.Leads.FindLeadMatches;

/// <summary>Reads the matches of the phone and the email that are valid; with neither, there are none.</summary>
internal sealed class FindLeadMatchesQueryHandler(ILeadQueries leadQueries, ICurrentUser currentUser)
    : IQueryHandler<FindLeadMatchesQuery, LeadMatches>
{
    /// <inheritdoc />
    public async Task<Result<LeadMatches>> Handle(FindLeadMatchesQuery query, CancellationToken cancellationToken)
    {
        var phone = string.IsNullOrWhiteSpace(query.Phone) ? null : PhoneNumber.Create(query.Phone) is { IsSuccess: true } p ? p.Value : null;
        var email = string.IsNullOrWhiteSpace(query.Email) ? null : Email.Create(query.Email) is { IsSuccess: true } e ? e.Value : null;
        if (phone is null && email is null)
            return new LeadMatches([], []);

        return await leadQueries.FindMatchesAsync(phone, email, query.ExceptLeadId, DataScope.For(currentUser), cancellationToken);
    }
}
