namespace AutoElite.Application.SignatureAgreements;

/// <summary>
/// Loads and adds the editions of the agreement on the electronic signature and the records of their acceptance; neither
/// is ever changed.
/// </summary>
public interface ISignatureAgreementRepository
{
    /// <summary>Loads the edition in force, the one with the highest number.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The edition, or <see langword="null"/> if the school has published none yet.</returns>
    Task<SignatureAgreement?> GetCurrentAsync(CancellationToken cancellationToken = default);

    /// <summary>Starts tracking a new edition; it is inserted on the next save.</summary>
    /// <param name="agreement">The new edition.</param>
    void Add(SignatureAgreement agreement);

    /// <summary>Loads the latest acceptance of the user, of any edition.</summary>
    /// <param name="userId">The identifier of the user.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The acceptance, or <see langword="null"/> if the user has accepted none.</returns>
    Task<SignatureAgreementAcceptance?> GetLatestAcceptanceAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Starts tracking a new acceptance; it is inserted on the next save.</summary>
    /// <param name="acceptance">The acceptance.</param>
    void Add(SignatureAgreementAcceptance acceptance);
}
