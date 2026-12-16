namespace AutoElite.Application.SignatureAgreements.GetSignatureAgreement;

/// <summary>Reads the edition in force, or fails if the school has published none.</summary>
internal sealed class GetSignatureAgreementQueryHandler(ISignatureAgreementRepository agreementRepository, ICurrentUser currentUser)
    : IQueryHandler<GetSignatureAgreementQuery, MySignatureAgreement>
{
    /// <inheritdoc />
    public async Task<Result<MySignatureAgreement>> Handle(GetSignatureAgreementQuery query, CancellationToken cancellationToken)
    {
        var current = await agreementRepository.GetCurrentAsync(cancellationToken);
        if (current is null)
            return Result.Failure<MySignatureAgreement>(ApplicationErrors.NotFound<SignatureAgreement>());

        var acceptance = await agreementRepository.GetLatestAcceptanceAsync(currentUser.GetRequiredUserId(), cancellationToken);
        var acceptedAtUtc = acceptance?.AgreementId == current.Id ? acceptance.AcceptedAtUtc : (DateTime?)null;

        return new MySignatureAgreement(current.Edition, current.Text, current.PublishedAtUtc, acceptedAtUtc);
    }
}
