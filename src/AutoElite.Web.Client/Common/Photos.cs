using AutoElite.Client.Api;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Common;

/// <summary>
/// The pictures the pages show, the photos of people and the illustrations of questions: each document read from the
/// API once and kept as a data address, so that the same face in a list and in the frame loads once.
/// </summary>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class Photos(Func<AutoEliteApiClient> createApi)
{
    // The photos read so far, by their documents, or the reads under way.
    private readonly Dictionary<Guid, Task<string?>> _photos = [];

    /// <summary>Gives the address of a photo for an image.</summary>
    /// <param name="documentId">The document of the photo.</param>
    /// <returns>The data address of the photo, or <see langword="null"/> when it cannot be read.</returns>
    public Task<string?> AddressOfAsync(Guid documentId)
    {
        if (!_photos.TryGetValue(documentId, out var photo))
            _photos[documentId] = photo = ReadAsync(documentId);

        return photo;
    }

    private async Task<string?> ReadAsync(Guid documentId)
    {
        try
        {
            var response = await createApi().Api.V1.Documents[documentId].GetAsync();
            if (response is null)
                return null;

            await using (response)
            {
                using var content = new MemoryStream();
                await response.CopyToAsync(content);
                var bytes = content.ToArray();

                return $"data:{ImageTypeOf(bytes)};base64,{Convert.ToBase64String(bytes)}";
            }
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // The initials stand in; the photo is tried again on another page.
            _photos.Remove(documentId);
            return null;
        }
    }

    // The type of an image by its signature: the API accepts photos in JPEG, PNG and WebP.
    private static string ImageTypeOf(byte[] bytes) => bytes switch
    {
        [0x89, 0x50, 0x4E, 0x47, ..] => "image/png",
        [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp",
        _ => "image/jpeg"
    };
}
