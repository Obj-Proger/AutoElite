using AutoElite.Mobile.Localization;
using AutoElite.Mobile.Session;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// The profile photo of a person shown whole, opened from their avatar: the circle of an avatar leaves out the corners
/// of the square photo, which this page shows.
/// </summary>
/// <param name="photos">The photos downloaded while the application runs.</param>
public sealed class PhotoViewerViewModel(PhotoCache photos) : ViewModel, IQueryAttributable
{
    /// <summary>The name of the parameter with the <see cref="PhotoViewerRequest"/>.</summary>
    public const string PhotoParameter = "photo";

    private PhotoViewerRequest? _request;

    /// <summary>Gets the name of the person, the title of the page.</summary>
    public string Name
    {
        get;
        private set => SetProperty(ref field, value);
    } = string.Empty;

    /// <summary>Gets the photo, or <see langword="null"/> while it is read or when it cannot be.</summary>
    public ImageSource? Photo
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets why the photo cannot be shown, or <see langword="null"/>.</summary>
    public string? Message
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>Gets a value indicating whether the photo is read.</summary>
    public bool IsBusy
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!query.TryGetValue(PhotoParameter, out var value) || value is not PhotoViewerRequest request)
            return;

        _request = request;
        Name = request.Name;
    }

    /// <summary>Reads the photo, which the avatar has mostly downloaded already.</summary>
    /// <returns>A task that completes when the photo is shown.</returns>
    public async Task LoadAsync()
    {
        if (_request is not { } request || Photo is not null || IsBusy)
            return;

        IsBusy = true;
        Message = null;
        try
        {
            if (await photos.ReadAsync(request.DocumentId) is { } bytes)
                Photo = ImageSource.FromStream(() => new MemoryStream(bytes));
            else
                Message = AppTexts.Get("PhotoViewer.Unavailable");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
