namespace AutoElite.Client.Authentication;

/// <summary>
/// Gives the name of the device an application runs on, such as «Pixel 8», which the sessions of the user and the access
/// log show. An application registers one when it knows the name; without it the API names the device from the browser
/// or the HTTP client.
/// </summary>
/// <param name="read">Reads the name of the device.</param>
public sealed class ClientDeviceName(Func<string?> read)
{
    /// <summary>Reads the name of the device, if known.</summary>
    public string? Read() => read();
}
