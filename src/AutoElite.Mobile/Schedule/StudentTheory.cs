using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The theory of a student: their programme topic by topic, read from the API or, without a network, from the device, a
/// topic with its materials and the ways to make it up, and what the student does on it: a test on the topic, a topic
/// marked studied, a lesson of another group to come to as a guest. Everything but reading needs the network.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class StudentTheory(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the theory of the student on a contract.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The programme, with where the student stands on each topic.</returns>
    public Task<Cached<StudentTheoryDetails>> ReadAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"me/theory/{contractId:N}"),
            token => createApi().Api.V1.Me.Theory[contractId].GetAsync(cancellationToken: token),
            StudentTheoryDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads a topic of the programme with its materials, the lessons on it and the ways to make it up.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The topic.</returns>
    public Task<Cached<StudentTopicDetails>> ReadTopicAsync(Guid contractId, Guid topicId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"me/theory/{contractId:N}/topics/{topicId:N}"),
            token => createApi().Api.V1.Me.Theory[contractId].Topics[topicId].GetAsync(cancellationToken: token),
            StudentTopicDetails.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Starts a test on a topic the student studies on their own.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The questions of the test.</returns>
    public async Task<TopicCheckDetails> StartCheckAsync(Guid contractId, Guid topicId, CancellationToken cancellationToken) =>
        await createApi().Api.V1.Me.Theory[contractId].Topics[topicId].Check.PostAsync(cancellationToken: cancellationToken)
            ?? throw new HttpRequestException("The test was not started.");

    /// <summary>Sends the answers of a test, which counts the topic once passed.</summary>
    /// <param name="checkId">The test.</param>
    /// <param name="answers">The option chosen for each question.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>How the test went.</returns>
    public async Task<TopicCheckResult> SubmitCheckAsync(
        Guid checkId, IReadOnlyDictionary<Guid, Guid> answers, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(answers);
        var command = new SubmitTopicCheckCommand
        {
            CheckId = checkId,
            Answers = [.. answers.Select(answer => new TopicCheckAnswer { QuestionId = answer.Key, OptionId = answer.Value })]
        };

        return await createApi().Api.V1.Me.Theory.Checks[checkId].PostAsync(command, cancellationToken: cancellationToken)
            ?? throw new HttpRequestException("The test was not checked.");
    }

    /// <summary>Marks a topic with no test studied, which counts it when the school allows it.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the topic is marked.</returns>
    public Task MarkStudiedAsync(Guid contractId, Guid topicId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Me.Theory[contractId].Topics[topicId].Studied.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Signs the student up to a lesson of another group as a guest.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the student is signed up.</returns>
    public Task JoinAsGuestAsync(Guid contractId, Guid lessonId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Me.Theory[contractId].GuestLessons[lessonId].PostAsync(cancellationToken: cancellationToken);

    /// <summary>Takes back the student's sign-up to a lesson of another group.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="lessonId">The lesson.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the sign-up is taken back.</returns>
    public Task LeaveAsGuestAsync(Guid contractId, Guid lessonId, CancellationToken cancellationToken) =>
        createApi().Api.V1.Me.Theory[contractId].GuestLessons[lessonId].DeleteAsync(cancellationToken: cancellationToken);
}
