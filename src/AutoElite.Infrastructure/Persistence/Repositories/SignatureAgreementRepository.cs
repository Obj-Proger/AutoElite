using AutoElite.Application.SignatureAgreements;

namespace AutoElite.Infrastructure.Persistence.Repositories;

/// <summary>Loads and adds the editions of the agreement on the electronic signature and their acceptances.</summary>
internal sealed class SignatureAgreementRepository(AutoEliteDbContext dbContext) : ISignatureAgreementRepository
{
    /// <inheritdoc />
    public Task<SignatureAgreement?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        dbContext.Set<SignatureAgreement>().OrderByDescending(agreement => agreement.Edition).FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(SignatureAgreement agreement) => dbContext.Set<SignatureAgreement>().Add(agreement);

    /// <inheritdoc />
    public Task<SignatureAgreementAcceptance?> GetLatestAcceptanceAsync(Guid userId, CancellationToken cancellationToken = default) =>
        dbContext.Set<SignatureAgreementAcceptance>()
            .Where(acceptance => acceptance.UserId == userId)
            .OrderByDescending(acceptance => acceptance.Edition)
            .FirstOrDefaultAsync(cancellationToken);

    /// <inheritdoc />
    public void Add(SignatureAgreementAcceptance acceptance) => dbContext.Set<SignatureAgreementAcceptance>().Add(acceptance);
}
