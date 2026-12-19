using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Client.Offline.Actions;

/// <summary>
/// An attempt at the exam in the traffic police: a student reports their own, which counts once the staff confirm it, and
/// a manager records one that counts at once. The device chooses its identifier, so that an attempt sent again from the
/// queue is not recorded twice.
/// </summary>
/// <param name="AttemptId">The identifier the device chose for the attempt.</param>
/// <param name="ContractId">The contract of the student.</param>
/// <param name="Part">The part of the exam.</param>
/// <param name="Outcome">How it went, or that the attempt is booked.</param>
/// <param name="TakenOn">The day.</param>
/// <param name="TakenAt">The time, if known.</param>
/// <param name="Score">Penalty points of driving or mistakes of theory, if known.</param>
/// <param name="Office">The office of the traffic police, if given.</param>
public sealed record RecordStateExamAttempt(
    Guid AttemptId,
    Guid ContractId,
    ExamKind Part,
    StateExamOutcome Outcome,
    DateOnly TakenOn,
    TimeOnly? TakenAt = null,
    int? Score = null,
    string? Office = null) : OfflineAction
{
    /// <inheritdoc />
    public override Task SendAsync(AutoEliteApiClient api, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(api);

        return api.Api.V1.Contracts[ContractId].StateExamAttempts.PostAsync(
            new RecordStateExamAttemptCommand
            {
                AttemptId = AttemptId,
                ContractId = ContractId,
                Part = Part,
                Outcome = Outcome,
                TakenOn = new Date(TakenOn.Year, TakenOn.Month, TakenOn.Day),
                TakenAt = TakenAt is { } time ? new Time(time.Hour, time.Minute, 0) : null,
                Score = Score,
                Office = Office
            },
            cancellationToken: cancellationToken);
    }
}
