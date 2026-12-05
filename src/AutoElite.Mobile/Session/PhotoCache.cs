using System.Collections.Concurrent;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Session;

/// <summary>
/// The profile photos of people, downloaded once while the application runs. A new photo is a new document, so a photo
/// downloaded never changes; the avatars of a list showing one person many times ask for it once.
/// </summary>
/// <param name="account">The account of the user, through which a photo is downloaded.</param>
public sealed class PhotoCache(UserAccount account)
{
    // A photo of the profile is a small JPEG; the most kept spares the memory of a device in a large school.
    private const int MostPhotos = 300;

    private readonly ConcurrentDictionary<Guid, Lazy<Task<byte[]?>>> _photos = new();

    /// <summary>Reads a photo, downloading it the first time.</summary>
    /// <param name="documentId">The document of the photo.</param>
    /// <returns>The image, or <see langword="null"/> when it cannot be downloaded now, which is tried again next time.</returns>
    public async Task<byte[]?> ReadAsync(Guid documentId)
    {
        if (_photos.Count >= MostPhotos)
            _photos.Clear();

        var photo = _photos.GetOrAdd(documentId, id => new Lazy<Task<byte[]?>>(() => DownloadAsync(id)));
        var bytes = await photo.Value;
        if (bytes is null)
            _photos.TryRemove(new KeyValuePair<Guid, Lazy<Task<byte[]?>>>(documentId, photo));

        return bytes;
    }

    private async Task<byte[]?> DownloadAsync(Guid documentId)
    {
        try
        {
            return await account.ReadPhotoAsync(documentId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
            or InvalidOperationException)
        {
            return null;
        }
    }
}
