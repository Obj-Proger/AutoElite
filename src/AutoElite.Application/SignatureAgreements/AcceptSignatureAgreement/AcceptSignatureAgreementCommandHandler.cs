using AutoElite.Application.Users.Sessions;

namespace AutoElite.Application.SignatureAgreements.AcceptSignatureAgreement;

/// <summary>
/// Records the acceptance of the edition in force; a second acceptance of the same edition changes nothing, and an
/// edition replaced while the user read it is refused, so that the user reads the new one.
/// </summary>
internal sealed class AcceptSignatureAgreementCommandHandler(
    ISignatureAgreementRepository agreementRepository,
    ICurrentUser currentUser,
    IClientContext clientContext,
    TimeProvider timeProvider) : ICommandHandler<AcceptSignatureAgreementCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(AcceptSignatureAgreementCommand command, CancellationToken cancellationToken)
    {
        var current = await agreementRepository.GetCurrentAsync(cancellationToken);
        if (current is null)
            return Result.Failure(ApplicationErrors.NotFound<SignatureAgreement>());

        if (current.Edition != command.Edition)
            return Result.Failure(ApplicationErrors.SignatureAgreement.EditionOutdated);

        var userId = currentUser.GetRequiredUserId();
        var latest = await agreementRepository.GetLatestAcceptanceAsync(userId, cancellationToken);
        if (latest?.AgreementId == current.Id)
            return Result.Success();

        agreementRepository.Add(SignatureAgreementAcceptance.Record(
            userId,
            current,
            timeProvider.GetUtcNow().UtcDateTime,
            clientContext.Address,
            DeviceNames.Describe(null, clientContext.UserAgent)));

        return Result.Success();
    }
}
