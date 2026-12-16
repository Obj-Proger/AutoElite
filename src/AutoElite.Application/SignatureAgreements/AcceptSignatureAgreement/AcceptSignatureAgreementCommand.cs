namespace AutoElite.Application.SignatureAgreements.AcceptSignatureAgreement;

/// <summary>
/// Accepts the edition of the agreement the user read: from then on the user may sign documents in the system with the
/// key the agreement describes. The time, the address and the device are recorded with it.
/// </summary>
/// <param name="Edition">The number of the edition the user read; it must still be the one in force.</param>
public sealed record AcceptSignatureAgreementCommand(int Edition) : ICommand;
