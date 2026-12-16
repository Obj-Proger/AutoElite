using AutoElite.Application.SignatureAgreements;
using AutoElite.Domain.Entities;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakeSignatureAgreementRepository : ISignatureAgreementRepository
{
    public List<SignatureAgreement> Agreements { get; } = [];

    public List<SignatureAgreementAcceptance> Acceptances { get; } = [];

    public Task<SignatureAgreement?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Agreements.MaxBy(agreement => agreement.Edition));

    public void Add(SignatureAgreement agreement) => Agreements.Add(agreement);

    public Task<SignatureAgreementAcceptance?> GetLatestAcceptanceAsync(Guid userId, CancellationToken cancellationToken = default) =>
        Task.FromResult(Acceptances.Where(acceptance => acceptance.UserId == userId).MaxBy(acceptance => acceptance.Edition));

    public void Add(SignatureAgreementAcceptance acceptance) => Acceptances.Add(acceptance);
}
