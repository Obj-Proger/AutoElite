using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// The driving practice of the students: the hours, the limits and the own instructor of a contract, its skills and
/// lessons, the waiting list, the typical week of an instructor and the instructors of the office. What is read is kept
/// on the device, so that it is seen without a network; booking, cancelling, choosing an instructor, the waiting list
/// and the typical week need the network, since others may take the time meanwhile.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class PracticeBook(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the practice of a contract: its hours, limits, own instructor and what the student waits for.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The practice.</returns>
    public Task<Cached<ContractPractice>> ReadAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            KeyOf(contractId, "practice"),
            token => createApi().Api.V1.DrivingPractice.Contracts[contractId].GetAsync(cancellationToken: token),
            ContractPractice.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the skills of a contract with their latest grades; a student sees the ones opened to them.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The skills in the order of the school.</returns>
    public Task<Cached<IReadOnlyList<SkillProgressItem>>> ReadSkillsAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            KeyOf(contractId, "skills"),
            token => createApi().Api.V1.DrivingPractice.Contracts[contractId].Skills.GetAsync(cancellationToken: token),
            SkillProgressItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the driving lessons of a contract, held, missed and ahead.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The lessons.</returns>
    public Task<Cached<IReadOnlyList<StudentDrivingLessonItem>>> ReadLessonsAsync(Guid contractId, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            KeyOf(contractId, "practice-lessons"),
            token => createApi().Api.V1.DrivingPractice.Contracts[contractId].Lessons.GetAsync(cancellationToken: token),
            StudentDrivingLessonItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>
    /// Keeps on the device what completing the lessons of these contracts needs, so that an instructor grades the skills
    /// where there is no network. What cannot be read now is left as it was.
    /// </summary>
    /// <param name="contractIds">The contracts of the lessons soon to complete.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when all is kept.</returns>
    public async Task PrepareAsync(IEnumerable<Guid> contractIds, CancellationToken cancellationToken)
    {
        try
        {
            foreach (var contractId in contractIds.Distinct())
            {
                await ReadSkillsAsync(contractId, cancellationToken);
                await ReadLessonsAsync(contractId, cancellationToken);
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The network went away; the lessons are completed with what the device has.
        }
    }

    /// <summary>Chooses which skills the student of a contract sees.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="skillIds">The skills the student sees from now on.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the choice is saved.</returns>
    public Task OpenSkillsAsync(Guid contractId, IEnumerable<Guid> skillIds, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.Contracts[contractId].OpenSkills.PutAsync(
            new OpenSkillsCommand { ContractId = contractId, SkillIds = [.. skillIds.Cast<Guid?>()] },
            cancellationToken: cancellationToken);

    /// <summary>Reads the instructors a contract can have as its own, with their free windows.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The instructors.</returns>
    public async Task<IReadOnlyList<InstructorOption>> ReadInstructorOptionsAsync(Guid contractId, CancellationToken cancellationToken) =>
        await createApi().Api.V1.DrivingPractice.Contracts[contractId].InstructorOptions.GetAsync(cancellationToken: cancellationToken) ?? [];

    /// <summary>Makes an instructor the own one of a contract; the lessons already booked stay.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="instructorId">The instructor.</param>
    /// <param name="reason">Why, if the user says.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the instructor is changed.</returns>
    public Task ChooseInstructorAsync(Guid contractId, Guid instructorId, string? reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.Contracts[contractId].Instructor.PutAsync(
            new ChooseOwnInstructorCommand { ContractId = contractId, InstructorId = instructorId, Reason = reason },
            cancellationToken: cancellationToken);

    /// <summary>Puts the student of a contract on the waiting list, or changes what they wait for.</summary>
    /// <param name="wish">What the student waits for.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the wish is saved.</returns>
    public Task WaitAsync(JoinWaitingListCommand wish, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(wish);

        return createApi().Api.V1.DrivingPractice.Contracts[wish.ContractId!.Value].WaitingList.PutAsync(
            wish, cancellationToken: cancellationToken);
    }

    /// <summary>Takes the student of a contract off the waiting list.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when they are off the list.</returns>
    public Task StopWaitingAsync(Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.Contracts[contractId].WaitingList.DeleteAsync(cancellationToken: cancellationToken);

    /// <summary>Turns down the window held for the student of a contract; it goes to the next one waiting.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the window is turned down.</returns>
    public Task PassAsync(Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.Contracts[contractId].WaitingList.Pass.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Books a window for a contract.</summary>
    /// <param name="slotId">The window.</param>
    /// <param name="contractId">The contract.</param>
    /// <param name="comment">The comment to the other side, if any.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the window is booked.</returns>
    public Task BookAsync(Guid slotId, Guid contractId, string? comment, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].Book.PostAsync(
            new BookDrivingSlotCommand { SlotId = slotId, ContractId = contractId, Comment = comment },
            cancellationToken: cancellationToken);

    /// <summary>Cancels the booking of a lesson that has not started.</summary>
    /// <param name="slotId">The window of the lesson.</param>
    /// <param name="reason">Why.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the booking is cancelled.</returns>
    public Task CancelAsync(Guid slotId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].CancelBooking.PostAsync(
            new CancelDrivingBookingCommand { SlotId = slotId, Reason = reason }, cancellationToken: cancellationToken);

    /// <summary>Gives back to a student what a missed lesson cost: the hours burned or the service charged.</summary>
    /// <param name="slotId">The window of the lesson.</param>
    /// <param name="bookingId">The booking.</param>
    /// <param name="reason">Why, which the student reads.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when it is given back.</returns>
    public Task ForgiveAsync(Guid slotId, Guid bookingId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingSlots[slotId].Bookings[bookingId].Forgive.PostAsync(
            new ForgiveMissedLessonCommand { SlotId = slotId, BookingId = bookingId, Reason = reason },
            cancellationToken: cancellationToken);

    /// <summary>Tells which limit of the school a lesson goes past, which holds a student back but not the staff.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="slot">The window.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The notice, or <see langword="null"/> within the limits.</returns>
    public async Task<string?> ReadBookingNoticeAsync(Guid contractId, DrivingSlotItem slot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var notice = await createApi().Api.V1.DrivingPractice.Contracts[contractId].BookingNotice.GetAsync(
            request =>
            {
                request.QueryParameters.InstructorId = slot.InstructorId;
                request.QueryParameters.StartUtc = slot.StartUtc;
                request.QueryParameters.EndUtc = slot.EndUtc;
            },
            cancellationToken);

        return string.IsNullOrWhiteSpace(notice?.Text) ? null : notice.Text;
    }

    /// <summary>Reads the students of the signed-in instructor, or those without an instructor whom they can take.</summary>
    /// <param name="withoutInstructor">Whether to read those without an instructor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The students with the hours of their contracts.</returns>
    public Task<Cached<IReadOnlyList<PracticeStudentItem>>> ReadStudentsAsync(bool withoutInstructor, CancellationToken cancellationToken) =>
        cache.GetListAsync(
            withoutInstructor ? "practice/students/free" : "practice/students/mine",
            token => createApi().Api.V1.DrivingPractice.Students.GetAsync(
                request => request.QueryParameters.WithoutInstructor = withoutInstructor, token),
            PracticeStudentItem.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Makes the signed-in instructor the own one of a contract without an instructor.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the student is taken.</returns>
    public Task TakeAsync(Guid contractId, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.Contracts[contractId].Take.PostAsync(cancellationToken: cancellationToken);

    /// <summary>Gives up a student of the signed-in instructor.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="reason">Why, which the student and the manager read.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the student is without an instructor.</returns>
    public Task ReleaseAsync(Guid contractId, string reason, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.Contracts[contractId].Release.PostAsync(
            new ReleaseStudentCommand { ContractId = contractId, Reason = reason }, cancellationToken: cancellationToken);

    /// <summary>Reads the instructors and the vehicles that the schedule of the office is made of.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The instructors and the vehicles.</returns>
    public Task<Cached<ScheduleColumns>> ReadColumnsAsync(CancellationToken cancellationToken) =>
        cache.GetAsync(
            "practice/columns",
            token => createApi().Api.V1.DrivingPractice.ScheduleColumns.GetAsync(cancellationToken: token),
            ScheduleColumns.CreateFromDiscriminatorValue,
            cancellationToken);

    /// <summary>Reads the typical week of the signed-in instructor.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The week, or <see langword="null"/> if none is saved yet.</returns>
    public async Task<TypicalWeekDetails?> ReadTypicalWeekAsync(CancellationToken cancellationToken) =>
        (await createApi().Api.V1.DrivingPractice.TypicalWeek.GetAsync(cancellationToken: cancellationToken))?.Week;

    /// <summary>Tells which windows a typical week would open.</summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The windows to open, open already and skipped.</returns>
    public Task<TypicalWeekPreview?> PreviewTypicalWeekAsync(TypicalWeekInput week, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.TypicalWeek.Preview.PostAsync(
            new PreviewTypicalWeekQuery { Week = week }, cancellationToken: cancellationToken);

    /// <summary>Saves the typical week of the signed-in instructor and opens its windows.</summary>
    /// <param name="week">The week.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A task that completes when the week is saved.</returns>
    public Task SaveTypicalWeekAsync(TypicalWeekInput week, CancellationToken cancellationToken) =>
        createApi().Api.V1.DrivingPractice.TypicalWeek.PutAsync(
            new SaveTypicalWeekCommand { Week = week, OpenNow = true }, cancellationToken: cancellationToken);

    private static string KeyOf(Guid contractId, string part) =>
        string.Create(CultureInfo.InvariantCulture, $"contracts/{contractId:N}/{part}");
}
