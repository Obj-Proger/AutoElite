using System.Globalization;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using AutoElite.Client.Offline;

namespace AutoElite.Mobile.Schedule;

/// <summary>
/// What an instructor reads about a student they teach: the progress of each contract, without its money, read from the
/// API or, without a network, from the device.
/// </summary>
/// <param name="cache">What the user last read.</param>
/// <param name="createApi">Creates the client of the API.</param>
public sealed class StudentProgressBook(OfflineCache cache, Func<AutoEliteApiClient> createApi)
{
    /// <summary>Reads the progress of a student.</summary>
    /// <param name="studentId">The student.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The progress.</returns>
    public Task<Cached<StudentProgress>> ReadProgressAsync(Guid studentId, CancellationToken cancellationToken) =>
        cache.GetAsync(
            string.Create(CultureInfo.InvariantCulture, $"students/{studentId:N}/progress"),
            token => createApi().Api.V1.Students[studentId].Progress.GetAsync(cancellationToken: token),
            StudentProgress.CreateFromDiscriminatorValue,
            cancellationToken);
}
