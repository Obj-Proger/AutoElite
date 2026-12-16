using AutoElite.Mobile.Localization;

namespace AutoElite.Mobile.Pages;

/// <summary>
/// Hands the recovery codes to the share sheet of the phone, so that the user keeps them where they choose: a password
/// manager, a note or a message to themselves. The application keeps no copy.
/// </summary>
internal static class RecoveryCodeSharing
{
    /// <summary>Opens the share sheet with the codes, one on a line, under a line that says what they are.</summary>
    /// <param name="codes">The recovery codes.</param>
    /// <returns>A task that completes when the sheet is closed.</returns>
    public static Task ShareAsync(IEnumerable<string> codes)
    {
        var text = AppTexts.Format("RecoveryCodes.ShareText", ApiAddress.Current.Host) + Environment.NewLine + Environment.NewLine
            + string.Join(Environment.NewLine, codes);

        return Share.Default.RequestAsync(new ShareTextRequest { Text = text, Title = AppTexts.Get("RecoveryCodes.Title") });
    }
}
