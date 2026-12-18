using AutoElite.Application.Pricing;
using AutoElite.Application.Settings;

namespace AutoElite.Application.StudentPaths;

/// <summary>
/// Charges a retake of the internal exam beyond the free ones: the service the school chose is added to the contract
/// as provided, since the student came to the exam.
/// </summary>
internal sealed class ExamRetakes(
    IStudentPathReader reader, SchoolSettingsProvider settingsProvider, IAdditionalServiceRepository serviceRepository)
{
    /// <summary>
    /// Adds the retake service to the contract when the result just recorded is a paid retake. Nothing is charged when the
    /// school charges no service, the service is hidden or in another currency, or the contract is closed.
    /// </summary>
    /// <param name="contract">The contract, tracked by the unit of work.</param>
    /// <param name="kind">The part of the exam.</param>
    /// <param name="examId">The exam whose result was just recorded.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns><see langword="true"/> if the retake was charged.</returns>
    public async Task<bool> ChargeIfPaidAsync(Contract contract, ExamKind kind, Guid examId, DateTime utcNow, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (settings.ExamRetakeServiceId is not { } serviceId || contract.Status != ContractStatus.Active)
            return false;

        var earlier = await reader.CountOtherExamResultsAsync(contract.Id, kind, examId, cancellationToken);
        if (!StudentPathPolicy.IsPaidRetake(earlier, settings.FreeExamRetakes))
            return false;

        var service = await serviceRepository.GetByIdAsync(serviceId, cancellationToken);
        if (service is null)
            return false;

        var line = contract.AddService(service, 1, utcNow);
        if (line.IsFailure)
            return false;

        contract.MarkServiceProvided(line.Value.Id, true);

        return true;
    }
}
