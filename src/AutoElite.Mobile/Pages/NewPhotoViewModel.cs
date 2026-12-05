using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Session;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The photo of the profile cut from the picture the user chose: the picture is read on the device, turned as the camera
/// held it, and the square the round frame shows is sent as a small JPEG, so that the photo looks the same in every
/// avatar and takes little room. Saving needs the network.
/// </summary>
public sealed class NewPhotoViewModel : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="NewPhotoRequest"/>.</summary>
    public const string PhotoParameter = "photo";

    private readonly UserAccount _account;
    private readonly AppChrome _chrome;
    private NewPhotoRequest? _request;

    /// <summary>Initializes a new instance of the <see cref="NewPhotoViewModel"/> class.</summary>
    /// <param name="account">The account of the user, which takes the photo.</param>
    /// <param name="chrome">The frame around the tabs, whose avatar shows the new photo.</param>
    public NewPhotoViewModel(UserAccount account, AppChrome chrome)
    {
        _account = account;
        _chrome = chrome;
        SaveCommand = new Command(async () => await SaveAsync(), () => Picture is not null && !IsBusy);
        CancelCommand = new Command(async () => await Shell.Current.GoToAsync(".."), () => !IsBusy);
    }

    /// <summary>Gets the picture to cut the photo from, or <see langword="null"/> while it is read or when it cannot be.</summary>
    public PhotoPicture? Picture
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            OnPropertyChanged(nameof(HasPicture));
            SaveCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets a value indicating whether the picture is shown, with how to choose the square.</summary>
    public bool HasPicture => Picture is not null;

    /// <summary>Gets or sets the square of the picture, in its pixels, that the frame shows.</summary>
    public Rect Square { get; set; }

    /// <summary>Gets or sets a value indicating whether the picture is large enough to zoom.</summary>
    public bool CanZoom
    {
        get;
        set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the picture could not be read or the photo could not be saved, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the picture is read or the photo is saved.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (!SetProperty(ref field, value))
                return;

            SaveCommand.ChangeCanExecute();
            CancelCommand.ChangeCanExecute();
        }
    }

    /// <summary>Gets the command that saves the photo and goes back to the profile.</summary>
    public Command SaveCommand { get; }

    /// <summary>Gets the command that goes back to the profile without a new photo.</summary>
    public Command CancelCommand { get; }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(PhotoParameter, out var value) && value is NewPhotoRequest request)
            _request = request;
    }

    /// <summary>Reads the picture, once, away from the screen, as a large one takes a moment.</summary>
    /// <returns>A task that completes when the picture is shown.</returns>
    public async Task LoadAsync()
    {
        if (_request is not { } request || Picture is not null || IsBusy)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            Picture = await Task.Run(() => PhotoPicture.Read(request.Content));
            if (Picture is null)
                Message = AppTexts.Get("NewPhoto.Unreadable");
        }
        finally
        {
            IsBusy = false;
        }
    }

    /// <summary>Lets go of the picture once the page is left; one still read or cut is left to the collector.</summary>
    public void Release()
    {
        if (IsBusy)
            return;

        var picture = Picture;
        Picture = null;
        picture?.Dispose();
    }

    private async Task SaveAsync()
    {
        if (_request is not { } request || Picture is not { } picture)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            var square = Square;
            var photo = await Task.Run(() => picture.Cut(square.X, square.Y, square.Width));
            await _account.SetPhotoAsync(request.UserId, photo, CancellationToken.None);
            await _chrome.RefreshAsync(force: true);
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            Message = ProblemTexts.Of(exception);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
