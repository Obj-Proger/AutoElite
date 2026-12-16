using AutoElite.Application.SignatureAgreements;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads the editions of the agreement with the number of acceptances of each.</summary>
internal sealed class SignatureAgreementQueries(AutoEliteDbContext dbContext) : ISignatureAgreementQueries
{
    /// <inheritdoc />
    public async Task<SignatureAgreementEditions> GetEditionsAsync(CancellationToken cancellationToken = default)
    {
        var editions = await dbContext.Set<SignatureAgreement>().AsNoTracking()
            .OrderByDescending(agreement => agreement.Edition)
            .Select(agreement => new SignatureAgreementEdition(
                agreement.Edition,
                agreement.Text,
                agreement.PublishedAtUtc,
                dbContext.Set<SignatureAgreementAcceptance>().Count(acceptance => acceptance.AgreementId == agreement.Id)))
            .ToListAsync(cancellationToken);
        var activeUsers = await dbContext.Set<User>().AsNoTracking().CountAsync(user => user.IsActive, cancellationToken);

        return new SignatureAgreementEditions(editions, activeUsers);
    }
}
