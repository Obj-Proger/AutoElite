namespace AutoElite.Application.SignatureAgreements.GetSignatureAgreementEditions;

/// <summary>Reads the editions.</summary>
internal sealed class GetSignatureAgreementEditionsQueryHandler(ISignatureAgreementQueries agreementQueries)
    : IQueryHandler<GetSignatureAgreementEditionsQuery, SignatureAgreementEditions>
{
    /// <inheritdoc />
    public async Task<Result<SignatureAgreementEditions>> Handle(
        GetSignatureAgreementEditionsQuery query, CancellationToken cancellationToken) =>
        await agreementQueries.GetEditionsAsync(cancellationToken);
}
