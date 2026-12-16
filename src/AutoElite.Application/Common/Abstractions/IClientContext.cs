namespace AutoElite.Application.Common.Abstractions;

/// <summary>
/// Where the current request comes from: the network address of the client and the program it says it is. The log of
/// access to personal data, the sessions and the failed sign-ins record them. Outside a request both are absent.
/// </summary>
public interface IClientContext
{
    /// <summary>Gets the IP address of the client, as the host sees it behind its known proxies, if any.</summary>
    string? Address { get; }

    /// <summary>Gets the User-Agent header of the request, if any.</summary>
    string? UserAgent { get; }
}
