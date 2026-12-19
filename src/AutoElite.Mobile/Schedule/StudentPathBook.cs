using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using AutoElite.Client.Offline.Actions;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The way of a student from learning to the licence: the stage of a contract with its admission to the internal exam,
/// the attempts at the exam in the traffic police and the documents, read from the API or, without a network, from the
/// device; and what the staff and the student change on it. Reading works offline; an attempt at the exam in the traffic
/// police is sent through the queue of the device, the other changes need the network.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class StudentPathBook(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the way of the student of a contract.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The way, with the rules of the school that shape it.</returns>
    public Task<Cached<StudentPathDetails>> ReadAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"contracts/{contractId:N}/path"),
            token => createApi().Api.V1.Contracts[contractId].Path.GetAsync(cancellationToken: token),
            StudentPathDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>
    /// Records an attempt at the exam in the traffic police under the identifier the device chose for it, so that it can
    /// be sent again from the queue of actions without being recorded twice.
    /// </summary>
    /// <param name="attempt">The attempt.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the attempt is recorded.</returns>
    public Task RecordAttemptAsync(RecordStateExamAttempt attempt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attempt);

        return attempt.SendAsync(createApi(), cancellationToken);
    }

    /// <summary>Confirms an attempt the student reported, which then counts. It needs the network.</summary>
    /// <param name="attemptId">The attempt.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the attempt is confirmed.</returns>
    public Task ConfirmAttemptAsync(Guid attemptId, CancellationToken cancellationToken) =>
        createApi().Api.V1.StateExamAttempts[attemptId].Confirm.PostAsync(cancellationToken: cancellationToken);

    /// <summary>
    /// Admits the student of a contract to the internal exam by hand, with the reason, though the conditions of the school
    /// are not met. It needs the network.
    /// </summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="reason">Why the student is admitted.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the student is admitted.</returns>
    public Task AdmitAsync(Guid contractId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.Contracts[contractId].Admission.PostAsync(
            new AdmitStudentManuallyCommand { ContractId = contractId, Reason = reason }, cancellationToken: cancellationToken);

    /// <summary>Takes back the admission by hand of the student of a contract. It needs the network.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the admission is taken back.</returns>
    public Task RevokeAdmissionAsync(Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Contracts[contractId].Admission.DeleteAsync(cancellationToken: cancellationToken);

    /// <summary>Issues the certificate of the training of a contract. It needs the network.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="number">The number of the certificate.</param>
    /// <param name="issuedOn">The day it is issued.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the certificate is issued.</returns>
    public Task IssueCertificateAsync(Guid contractId, string number, DateOnly issuedOn, CancellationToken cancellationToken) =>
        createApi().Api.V1.Contracts[contractId].Certificate.PostAsync(
            new IssueCertificateCommand { ContractId = contractId, Number = number, IssuedOn = DateOf(issuedOn) },
            cancellationToken: cancellationToken);

    /// <summary>Records or replaces the medical certificate of a student. It needs the network.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="number">The number of the certificate.</param>
    /// <param name="categories">The categories it allows, if given.</param>
    /// <param name="issuedOn">The day it was issued.</param>
    /// <param name="validUntil">The last day it is valid.</param>
    /// <param name="documentId">The scan attached earlier, which is kept, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the certificate is recorded.</returns>
    public Task SetMedicalCertificateAsync(
        Guid studentId,
        string number,
        string? categories,
        DateOnly issuedOn,
        DateOnly validUntil,
        Guid? documentId,
        CancellationToken cancellationToken) =>
        createApi().Api.V1.Students[studentId].MedicalCertificate.PutAsync(
            new SetMedicalCertificateCommand
            {
                StudentId = studentId,
                Number = number,
                Categories = categories,
                IssuedOn = DateOf(issuedOn),
                ValidUntil = DateOf(validUntil),
                DocumentId = documentId
            },
            cancellationToken: cancellationToken);

    private static Date DateOf(DateOnly day) => new(day.Year, day.Month, day.Day);
}
