using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Common;

/// <summary>Attaches the files that the user chose to a record of the API.</summary>
public static class Uploads
{
    /// <summary>The largest file the API takes, in bytes.</summary>
    public const long MaxFileBytes = 20 * 1024 * 1024;

    /// <summary>The kinds of files the user is offered to choose.</summary>
    public const string Accepted = ".pdf,.jpg,.jpeg,.png,.webp,.docx,.xlsx";

    /// <summary>Attaches a file to a record.</summary>
    /// <param name="api">The client of the API.</param>
    /// <param name="file">The file that the user chose.</param>
    /// <param name="ownerKind">What the record is.</param>
    /// <param name="ownerId">The record.</param>
    /// <returns>The identifier of the new document.</returns>
    public static async Task<Guid?> AttachAsync(this AutoEliteApiClient api, IBrowserFile file, EntityKind ownerKind, Guid ownerId)
    {
        ArgumentNullException.ThrowIfNull(api);
        ArgumentNullException.ThrowIfNull(file);

        using var content = new MemoryStream();
        await using (var stream = file.OpenReadStream(MaxFileBytes))
        {
            await stream.CopyToAsync(content);
        }

        content.Position = 0;
        var form = new MultipartBody();
        form.AddOrReplacePart("file", string.IsNullOrEmpty(file.ContentType) ? "application/octet-stream" : file.ContentType, content, file.Name);
        form.AddOrReplacePart("ownerKind", "text/plain", ownerKind.ToString());
        form.AddOrReplacePart("ownerId", "text/plain", ownerId.ToString("D", CultureInfo.InvariantCulture));

        return (await api.AttachDocumentAsync(form)).Id;
    }

    /// <summary>Gives the size of a file, such as "240 KB".</summary>
    /// <param name="bytes">The size in bytes.</param>
    /// <param name="kilobytes">The unit of kilobytes.</param>
    /// <param name="megabytes">The unit of megabytes.</param>
    /// <returns>The size with its unit.</returns>
    public static string SizeOf(long bytes, string kilobytes, string megabytes) => bytes < 1024 * 1024
        ? string.Create(CultureInfo.CurrentCulture, $"{Math.Max(1, bytes / 1024)} {kilobytes}")
        : string.Create(CultureInfo.CurrentCulture, $"{bytes / 1024.0 / 1024.0:0.#} {megabytes}");
}
