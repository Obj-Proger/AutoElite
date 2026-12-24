using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The manager of a student on the page of today: their curator, who answers about the contract, the payments and the
/// training, with the office chat to write in and their phone to call; while there is none, the phone of the school.
/// </summary>
public sealed partial class HomeViewModel
{
    // The number the student calls: the curator's, else the school's.
    private string? _curatorPhone;

    /// <summary>Gets a value indicating whether the card of the manager is shown, once read.</summary>
    public bool ShowsCurator
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the student has a curator to write to.</summary>
    public bool HasCurator
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                WriteToCuratorCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the full name of the curator, or that none is assigned yet.</summary>
    public string CuratorName
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets what the curator answers about, or that the school answers while there is none.</summary>
    public string CuratorHint
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the command that opens the office chat with the curator.</summary>
    public Command WriteToCuratorCommand { get; }

    /// <summary>Gets the command that calls the curator, or the school while there is none.</summary>
    public Command CallCuratorCommand { get; }

    // The curator as last read; without a network and nothing read before, the card stays hidden.
    private async Task ShowCuratorAsync()
    {
        try
        {
            var mine = (await _contracts.ReadCuratorAsync(CancellationToken.None)).Value;
            var curator = mine.Curator;
            HasCurator = curator is not null;
            CuratorName = curator?.FullName ?? AppTexts.Get("Curator.None");
            CuratorHint = curator is null ? AppTexts.Get("Curator.NoneHint") : AppTexts.Get("Curator.Hint");
            _curatorPhone = new[] { curator?.Phone, mine.SchoolPhone }.FirstOrDefault(phone => !string.IsNullOrWhiteSpace(phone));
            CallCuratorCommand.ChangeCanExecute();
            ShowsCurator = true;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            // The card is shown once the curator can be read.
        }
    }

    // The office chat stays with the student when they are handed over: the new curator reads what was written before.
    private async Task WriteToCuratorAsync()
    {
        try
        {
            var chatId = await _chats.OpenOfficeAsync(null, CancellationToken.None);
            await Routes.OpenAsync(
                Routes.Chat,
                new Dictionary<string, object>
                {
                    [ChatViewModel.ChatParameter] = new ChatRequest(chatId, CuratorName, IsPersonal: true)
                });
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Status = ProblemTexts.Of(exception);
        }
    }

    private async Task CallCuratorAsync()
    {
        if (_curatorPhone is { } phone && !await PhoneCalls.CallAsync(phone))
            Status = AppTexts.Format("Student.PhoneCopied", phone);
    }
}
