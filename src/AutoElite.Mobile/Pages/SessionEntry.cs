namespace AutoElite.Mobile.Pages;

/// <summary>A session of the user in the list of the security of the account.</summary>
/// <param name="Id">The session.</param>
/// <param name="Icon">The icon of the kind of device: a phone or a computer.</param>
/// <param name="Name">The device, such as «Pixel 8» or «Chrome on Windows».</param>
/// <param name="Details">The address and when the session was last used.</param>
/// <param name="IsCurrent">Whether it is the session of this phone, which cannot be ended here.</param>
/// <param name="EndCommand">The command that ends the session.</param>
public sealed record SessionEntry(Guid Id, string Icon, string Name, string Details, bool IsCurrent, Command EndCommand)
{
    /// <summary>Gets a value indicating whether the session can be ended from here.</summary>
    public bool CanEnd => !IsCurrent;
}
