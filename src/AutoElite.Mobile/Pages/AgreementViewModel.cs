using System.Collections.ObjectModel;
using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The agreement on the simple electronic signature, offered after signing in while the edition in force waits to be
/// accepted: its first paragraphs, the whole text on demand, accepting it or leaving it for later. Without it the user
/// signs no documents in the application; the school asks again at the next sign-in.
/// </summary>
/// <param name="account">The account of the user.</param>
public sealed class AgreementViewModel(UserAccount account) : ViewModel
{
    // How many paragraphs the folded text shows.
    private const int FoldedParagraphs = 3;

    private List<string> _paragraphs = [];

    /// <summary>Gets the paragraphs shown: the first ones, or all once the text is opened.</summary>
    public ObservableCollection<string> Paragraphs { get; } = [];

    /// <summary>Gets the first line of the text, its heading.</summary>
    public string Heading
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the edition in force.</summary>
    public int Edition
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                OnPropertyChanged(nameof(OpenText));
        }
    }

    /// <summary>Gets the caption of the link that opens the whole text, with the edition.</summary>
    public string OpenText => AppTexts.Format("Agreement.OpenWhole", Edition);

    /// <summary>Gets a value indicating whether the text is folded and can be opened.</summary>
    public bool IsFolded
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the agreement is read and shown.</summary>
    public bool IsLoaded
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why reading or accepting failed, or <see langword="null"/>.</summary>
    public string? Error
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the agreement is being read or accepted.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
                AcceptCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that opens the whole text.</summary>
    public Command OpenCommand => field ??= new Command(Open);

    /// <summary>Gets the command that accepts the edition.</summary>
    public Command AcceptCommand => field ??= new Command(async () => await AcceptAsync(), () => IsLoaded && !IsBusy);

    /// <summary>Gets the command that leaves the agreement for later.</summary>
    public Command LaterCommand => field ??= new Command(async () => await Routes.GoToAsync(Routes.Home));

    /// <summary>Reads the edition in force; one that is accepted already, or none, leaves the page at once.</summary>
    /// <returns>A task that completes when the agreement is shown.</returns>
    public async Task LoadAsync()
    {
        if (IsLoaded)
            return;

        IsBusy = true;
        Error = null;
        try
        {
            var agreement = await account.GetSignatureAgreementAsync(CancellationToken.None);
            if (agreement is not { Edition: { } edition } || agreement.AcceptedAtUtc is not null)
            {
                await Routes.GoToAsync(Routes.Home);

                return;
            }

            var lines = (agreement.Text ?? string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            Heading = lines.FirstOrDefault() ?? string.Empty;
            _paragraphs = lines.Skip(1).ToList();
            Edition = edition;
            Show(_paragraphs.Take(FoldedParagraphs));
            IsFolded = _paragraphs.Count > FoldedParagraphs;
            IsLoaded = true;
            AcceptCommand.ChangeCanExecute();
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Error = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void Open()
    {
        Show(_paragraphs);
        IsFolded = false;
    }

    private void Show(IEnumerable<string> paragraphs)
    {
        Paragraphs.Clear();
        foreach (var paragraph in paragraphs)
            Paragraphs.Add(paragraph);
    }

    private async Task AcceptAsync()
    {
        IsBusy = true;
        Error = null;
        try
        {
            await account.AcceptSignatureAgreementAsync(Edition, CancellationToken.None);
            await Routes.GoToAsync(Routes.Home);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException)
        {
            Error = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
