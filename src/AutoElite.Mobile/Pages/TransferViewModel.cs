using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Schedule;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// A student transferred to another group of their course: the active groups to choose from, then what the transfer
/// keeps and the debt it leaves (topics the new group already went through and the old one had not reached), worked
/// out before anything is done. It needs the network.
/// </summary>
public sealed class TransferViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="TransferRequest"/>.</summary>
    public const string StudentParameter = "student";

    private readonly TheoryOffice _office;
    private TransferRequest? _request;
    private int _version;

    /// <summary>Initializes a new instance of the <see cref="TransferViewModel"/> class.</summary>
    /// <param name="office">Reads the groups and transfers the student.</param>
    public TransferViewModel(TheoryOffice office)
    {
        _office = office;
        TransferCommand = new Command(async () => await TransferAsync(), () => !IsBusy && Chosen is not null && Keeps is not null);
    }

    /// <summary>Gets the name of the student.</summary>
    public string Student
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the group the student is in now.</summary>
    public string Current
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the other active groups of the course.</summary>
    public IReadOnlyList<GroupChoice> Groups
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(HasNoGroups));
        }
    } = [];

    /// <summary>Gets a value indicating whether the course has no other active group.</summary>
    public bool HasNoGroups => Groups.Count == 0 && Message is null;

    /// <summary>Gets the group chosen, or <see langword="null"/>.</summary>
    public GroupChoice? Chosen
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                TransferCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets what keeps counting after the transfer, or <see langword="null"/> before a group is chosen.</summary>
    public string? Keeps
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                TransferCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the debt the transfer leaves, or that it leaves none.</summary>
    public string? Debt
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the transfer leaves a debt.</summary>
    public bool HasDebt
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(DebtTone));
        }
    }

    /// <summary>Gets the tone of the debt: a warning when the transfer leaves one.</summary>
    public StatusTone DebtTone => HasDebt ? StatusTone.Warning : StatusTone.Success;

    /// <summary>Gets why the groups or the transfer could not be read or done, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether something is being done.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                TransferCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that transfers the student.</summary>
    public Command TransferCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(StudentParameter, out var value) || value is not TransferRequest request)
            return;

        _request = request;
        Student = request.Student;
        Current = AppTexts.Format("Transfer.Now", request.GroupName);
    }

    /// <summary>Reads the other active groups of the course.</summary>
    /// <returns>A task that completes when the page shows them.</returns>
    public async Task LoadAsync()
    {
        if (_request is not { } request || Groups.Count > 0)
            return;

        try
        {
            var groups = await _office.ReadGroupsAsync(request.CourseId, CancellationToken.None);
            Groups =
            [
                .. groups.Where(group => group.Id is { } id && id != request.GroupId).Select(group => new GroupChoice(
                    group.Id!.Value,
                    LessonTexts.DetailsOf(group.Name, group.BranchName),
                    AppTexts.Format("Transfer.Seats", group.CurrentMemberCount ?? 0, group.Capacity ?? 0),
                    new Command(async () => await ChooseAsync(group.Id!.Value))))
            ];
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            Message = ProblemTexts.Of(exception);
        }
    }

    private async Task ChooseAsync(Guid groupId)
    {
        if (_request is not { } request)
            return;

        foreach (var group in Groups)
            group.IsChosen = group.GroupId == groupId;

        Chosen = Groups.FirstOrDefault(group => group.IsChosen);
        Keeps = null;
        Debt = null;
        HasDebt = false;
        var version = ++_version;
        try
        {
            var preview = await _office.PreviewTransferAsync(request.ContractId, groupId, CancellationToken.None);
            if (version != _version)
                return;

            Keeps = AppTexts.Format("Transfer.Keeps", TheoryTexts.Hours(preview.CountedHours), TheoryTexts.Hours(preview.PlannedHours));
            var debt = preview.NewDebt ?? [];
            HasDebt = debt.Count > 0;
            Debt = HasDebt
                ? AppTexts.Format("Transfer.Debt", string.Join(", ", debt.Select(item => $"«{item.Title}», {TheoryTexts.Hours(item.MissedHours)}")))
                : AppTexts.Get("Transfer.NoDebt");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            if (version == _version)
                Message = ProblemTexts.Of(exception);
        }
    }

    private async Task TransferAsync()
    {
        if (_request is not { } request || Chosen is not { } group)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            await _office.TransferAsync(request.ContractId, group.GroupId, CancellationToken.None);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
