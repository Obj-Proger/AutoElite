using AutoElite.Application.Contracts;
using AutoElite.Application.Settings;

namespace AutoElite.Application.Payments.RegisterPayment;

/// <summary>
/// Records the payment on behalf of the caller and, if asked, confirms it; the method must be one the school accepts.
/// A payment sent again under the identifier the client chose is answered with the one already recorded.
/// </summary>
internal sealed class RegisterPaymentCommandHandler(
    IRepository<Payment> paymentRepository,
    ContractAccess contractAccess,
    SchoolSettingsProvider settingsProvider,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<RegisterPaymentCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(RegisterPaymentCommand command, CancellationToken cancellationToken)
    {
        var contractResult = await contractAccess.LoadAsync(command.ContractId, cancellationToken);
        if (contractResult.IsFailure)
            return Result.Failure<Guid>(contractResult.Error);

        if (command.PaymentId is { } paymentId && await paymentRepository.GetByIdAsync(paymentId, cancellationToken) is { } recorded)
        {
            return recorded.ContractId == command.ContractId
                ? recorded.Id
                : Result.Failure<Guid>(ApplicationErrors.Payment.IdTaken);
        }

        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (Enum.IsDefined(command.Method) && !settings.Accepts(command.Method))
            return Result.Failure<Guid>(ApplicationErrors.Payment.MethodNotAccepted);

        var contract = contractResult.Value;
        var amountResult = Money.Create(command.Amount, contract.Price.Currency);
        if (amountResult.IsFailure)
            return Result.Failure<Guid>(amountResult.Error);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var paymentResult = Payment.Register(
            contract,
            amountResult.Value,
            command.Method,
            command.Purpose,
            command.ExternalReference,
            currentUser.GetRequiredUserId(),
            utcNow,
            command.ReceiptNumber,
            command.PaymentId);
        if (paymentResult.IsFailure)
            return Result.Failure<Guid>(paymentResult.Error);

        var payment = paymentResult.Value;
        if (command.ConfirmNow)
        {
            var confirmResult = payment.Confirm(contract, utcNow);
            if (confirmResult.IsFailure)
                return Result.Failure<Guid>(confirmResult.Error);
        }

        paymentRepository.Add(payment);

        return payment.Id;
    }
}
