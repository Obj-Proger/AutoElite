namespace AutoElite.Application.SignatureAgreements.PublishSignatureAgreement;

/// <summary>Adds the edition after the one in force.</summary>
internal sealed class PublishSignatureAgreementCommandHandler(
    ISignatureAgreementRepository agreementRepository, TimeProvider timeProvider)
    : ICommandHandler<PublishSignatureAgreementCommand, int>
{
    /// <inheritdoc />
    public async Task<Result<int>> Handle(PublishSignatureAgreementCommand command, CancellationToken cancellationToken)
    {
        var current = await agreementRepository.GetCurrentAsync(cancellationToken);
        var agreementResult = SignatureAgreement.Publish(current, command.Text, timeProvider.GetUtcNow().UtcDateTime);
        if (agreementResult.IsFailure)
            return Result.Failure<int>(agreementResult.Error);

        agreementRepository.Add(agreementResult.Value);

        return agreementResult.Value.Edition;
    }
}
