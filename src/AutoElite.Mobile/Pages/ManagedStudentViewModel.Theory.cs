using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The theory of the student on their card: the academic hours that count out of the programme, the group and the
/// topics they owe, and their transfer to another group of the course, which the office does with the permission to
/// manage the groups.
/// </summary>
public sealed partial class ManagedStudentViewModel
{
    private TransferRequest? _transfer;

    /// <summary>Gets a value indicating whether the course of the student plans its theory, which the card shows.</summary>
    public bool HasTheory
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the group of the student and since when.</summary>
    public string TheoryGroup
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the academic hours that count out of those of the programme.</summary>
    public string TheoryCounted
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the share of the programme that counts, from 0 to 1.</summary>
    public double TheoryProgress
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets the topics the student owes, or that they owe nothing.</summary>
    public string TheoryDebt
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets a value indicating whether the user may transfer the student to another group.</summary>
    public bool CanTransfer
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                TransferCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that opens the transfer to another group.</summary>
    public Command TransferCommand { get; }

    // The theory of the active contract; a course without topics, or no network, leaves the card out.
    private async Task ReadTheoryAsync(StudentCard student)
    {
        var contract = (student.Contracts ?? []).Select(item => item?.Contract).OfType<ContractDetails>()
            .FirstOrDefault(item => item.Status == ContractStatus.Active);
        HasTheory = false;
        CanTransfer = false;
        _transfer = null;
        if (contract is not { Id: { } contractId })
            return;

        try
        {
            if (await _office.ReadStudentAsync(contractId, CancellationToken.None) is not { Topics.Count: > 0 } theory)
                return;

            var planned = theory.PlannedHours ?? 0;
            var counted = theory.CountedHours ?? 0;
            TheoryGroup = theory.Group is { } group
                ? AppTexts.Format(
                    "StaffTheory.Group",
                    group.Name,
                    group.EnrolledAtUtc?.ToLocalTime().ToString("d MMM", System.Globalization.CultureInfo.CurrentCulture))
                : AppTexts.Get("StaffTheory.NoGroup");
            TheoryCounted = AppTexts.Format("MyTheory.CountedOf", counted, TheoryTexts.Hours(planned));
            TheoryProgress = planned == 0 ? 0 : Math.Clamp((double)counted / planned, 0, 1);
            var missed = (theory.Topics ?? []).Where(topic => topic.State == TopicState.Missed).ToList();
            TheoryDebt = missed.Count == 0
                ? AppTexts.Get("StaffTheory.NoDebt")
                : AppTexts.Format(
                    "StaffTheory.Debt",
                    string.Join(", ", missed.Select(topic => $"«{topic.Title}», {TheoryTexts.Hours(topic.MissedHours)}")));
            HasTheory = true;

            if (theory.Group is { GroupId: { } groupId } current && theory.CourseId is { } courseId)
            {
                _transfer = new TransferRequest(contractId, Name, courseId, current.Name ?? string.Empty, groupId);
                CanTransfer = await _session.HoldsAsync(Permission.ManageStudyGroups, CancellationToken.None);
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            HasTheory = false;
        }
    }

    private async Task TransferAsync()
    {
        if (_transfer is { } request)
            await Routes.OpenAsync(Routes.TransferStudent, new Dictionary<string, object> { [TransferViewModel.StudentParameter] = request });
    }
}
