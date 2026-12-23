using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// What the staff change in the theory of a group from the application: a lesson cancelled or moved with the topics of
/// the lessons after it shifted, a student of another group added to a lesson as a guest, and a student transferred to
/// another group of the course. They change the schedule of other people, so they need the network.
/// </summary>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class TheoryOffice(Func<AutoEliteApiClient> createApi)
{
    /// <summary>Works out what a change of a lesson does to the schedule of its group, changing nothing.</summary>
    /// <param name="change">The change.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The lessons it would shift and add.</returns>
    public async Task<LessonChangePreview> PreviewChangeAsync(TheoryLessonChange change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);

        return await createApi().Api.V1.TheoryLessons[change.LessonId!.Value].Change.Preview.PostAsync(change, cancellationToken: cancellationToken)
            ?? throw new HttpRequestException("The change was not worked out.");
    }

    /// <summary>Cancels or moves a lesson, shifting the topics after it when asked.</summary>
    /// <param name="change">The change.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the schedule is changed.</returns>
    public Task ChangeAsync(TheoryLessonChange change, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(change);

        return createApi().Api.V1.TheoryLessons[change.LessonId!.Value].Change.PostAsync(change, cancellationToken: cancellationToken);
    }

    /// <summary>Lists the students of the other groups of the course who may come to a lesson as guests.</summary>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The students, those who missed a topic of the lesson first.</returns>
    public async Task<IReadOnlyList<GuestCandidateItem>> ReadGuestCandidatesAsync(Guid lessonId, CancellationToken cancellationToken) =>
        await createApi().Api.V1.TheoryLessons[lessonId].GuestCandidates.GetAsync(cancellationToken: cancellationToken) ?? [];

    /// <summary>Adds a student of another group to a lesson as a guest.</summary>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="contractId">The contract of the student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the guest is added.</returns>
    public Task AddGuestAsync(Guid lessonId, Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.TheoryLessons[lessonId].Guests.PostAsync(
            new AddLessonGuestCommand { LessonId = lessonId, ContractId = contractId }, cancellationToken: cancellationToken);

    /// <summary>Reads the theory of the student of a contract, as the staff see it.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The theory, or <see langword="null"/> if the course has none.</returns>
    public Task<StudentTheoryDetails?> ReadStudentAsync(Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Contracts[contractId].Theory.GetAsync(cancellationToken: cancellationToken);

    /// <summary>Lists the active groups of a course.</summary>
    /// <param name="courseId">The course.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The groups.</returns>
    public async Task<IReadOnlyList<StudyGroupListItem>> ReadGroupsAsync(Guid courseId, CancellationToken cancellationToken)
    {
        var page = await createApi().Api.V1.StudyGroups.GetAsync(
            request =>
            {
                request.QueryParameters.CourseId = courseId;
                request.QueryParameters.IsActive = true;
                request.QueryParameters.PageSize = 100;
            },
            cancellationToken);

        return page?.Items ?? [];
    }

    /// <summary>Works out what a transfer to another group keeps and what it adds to the debt, changing nothing.</summary>
    /// <param name="contractId">The contract of the student.</param>
    /// <param name="groupId">The new group.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>What the transfer keeps and the debt it leaves.</returns>
    public async Task<TransferPreview> PreviewTransferAsync(Guid contractId, Guid groupId, CancellationToken cancellationToken) =>
        await createApi().Api.V1.Contracts[contractId].TransferPreview.GetAsync(
            request => request.QueryParameters.ToGroupId = groupId, cancellationToken)
        ?? throw new HttpRequestException("The transfer was not worked out.");

    /// <summary>Transfers the student of a contract to another group of the course.</summary>
    /// <param name="contractId">The contract of the student.</param>
    /// <param name="groupId">The new group.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the student is in the new group.</returns>
    public Task TransferAsync(Guid contractId, Guid groupId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Contracts[contractId].Transfer.PostAsync(
            new TransferStudentCommand { ContractId = contractId, ToGroupId = groupId }, cancellationToken: cancellationToken);
}
