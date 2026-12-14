using AutoElite.Client;
using AutoElite.Client.Api;
using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Site;

/// <summary>
/// What the public pages show, read from the API: the school with its branches and courses, and the privacy policy.
/// Both are kept for a minute, so that the visitors of a busy hour cost the API one request a minute and the pages open
/// at once; a change in the settings shows within that minute.
/// </summary>
internal sealed class PublicSite
{
    private static readonly TimeSpan _keptFor = TimeSpan.FromMinutes(1);

    private readonly AutoEliteApiClient _api;
    private readonly IMemoryCache _cache;

    /// <summary>Initializes a new instance of the <see cref="PublicSite"/> class.</summary>
    /// <param name="httpClient">The HTTP client of the API, with its address.</param>
    /// <param name="cache">The cache of the host.</param>
    public PublicSite(HttpClient httpClient, IMemoryCache cache)
    {
        _api = AutoEliteApiClientFactory.Create(httpClient);
        _cache = cache;
    }

    /// <summary>Reads the school.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The school, or <see langword="null"/> while the API cannot be reached.</returns>
    public Task<PublicSchoolDetails?> GetSchoolAsync(CancellationToken cancellationToken) =>
        GetKeptAsync("school", () => _api.Api.V1.Public.School.GetAsync(cancellationToken: cancellationToken));

    /// <summary>Reads the current version of the privacy policy.</summary>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The policy, or <see langword="null"/> while the school has published none or the API cannot be reached.</returns>
    public Task<PrivacyPolicyDetails?> GetPrivacyPolicyAsync(CancellationToken cancellationToken) =>
        GetKeptAsync("privacy-policy", () => _api.Api.V1.Public.PrivacyPolicy.GetAsync(cancellationToken: cancellationToken));

    /// <summary>Sends a request of the form to the school.</summary>
    /// <param name="request">The request with the consent of the visitor.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The failure of the request, or <see langword="null"/> when the school received it.</returns>
    public async Task<Exception?> SubmitRequestAsync(SubmitLeadRequestCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _api.Api.V1.Leads.Requests.PostAsync(request, cancellationToken: cancellationToken);

            return null;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // A request refused for an outdated consent means the policy changed: the next page reads it again.
            _cache.Remove("school");
            _cache.Remove("privacy-policy");

            return exception;
        }
    }

    // Reads a value, or the one read less than a minute ago; a failure is not kept, so the next page tries again.
    private async Task<T?> GetKeptAsync<T>(string key, Func<Task<T?>> read)
        where T : class
    {
        if (_cache.TryGetValue(key, out T? kept))
            return kept;

        try
        {
            var value = await read();
            _cache.Set(key, value, _keptFor);

            return value;
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            return null;
        }
    }
}
