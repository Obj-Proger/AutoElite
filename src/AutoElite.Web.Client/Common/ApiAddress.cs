namespace AutoElite.Web.Common;

/// <summary>
/// The address of the API of the school, as the site reaches it: where a payment service sends its notifications, which
/// the administrator gives the service.
/// </summary>
/// <param name="BaseAddress">The address the paths of the API start from.</param>
public sealed record ApiAddress(Uri BaseAddress)
{
    /// <summary>Gives the address of a path of the API.</summary>
    /// <param name="path">The path, such as <c>api/v1/payments/notifications/yookassa</c>.</param>
    /// <returns>The full address.</returns>
    public Uri Of(string path) => new(BaseAddress, path);
}
