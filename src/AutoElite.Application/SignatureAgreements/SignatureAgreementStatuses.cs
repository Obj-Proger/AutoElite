namespace AutoElite.Application.SignatureAgreements;

/// <summary>Tells which edition a user still has to accept.</summary>
internal sealed class SignatureAgreementStatuses(ISignatureAgreementRepository agreementRepository)
{
    /// <summary>Reads whether the user accepted the agreement, and which edition.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The status, or <see langword="null"/> if the user has accepted no edition.</returns>
    public async Task<SignatureAgreementStatus?> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var acceptance = await agreementRepository.GetLatestAcceptanceAsync(userId, cancellationToken);
        if (acceptance is null)
            return null;

        var current = await agreementRepository.GetCurrentAsync(cancellationToken);

        return new SignatureAgreementStatus(acceptance.Edition, acceptance.AcceptedAtUtc, current?.Id == acceptance.AgreementId);
    }

    /// <summary>Finds the edition in force the user has not accepted yet.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The number of the edition, or <see langword="null"/> if there is none or the user accepted it.</returns>
    public async Task<int?> GetEditionToAcceptAsync(Guid userId, CancellationToken cancellationToken)
    {
        var current = await agreementRepository.GetCurrentAsync(cancellationToken);
        if (current is null)
            return null;

        var acceptance = await agreementRepository.GetLatestAcceptanceAsync(userId, cancellationToken);

        return acceptance?.AgreementId == current.Id ? null : current.Edition;
    }
}
