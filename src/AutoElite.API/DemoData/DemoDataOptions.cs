namespace AutoElite.API.DemoData;

/// <summary>
/// The demo data of development, from the optional <see cref="SectionName"/> section: a driving school in Moscow with
/// two branches, its staff, students at every stage of the training, a schedule behind and ahead, and questions with
/// pictures, so that every page of the website and of the application has something to show (see
/// <see cref="DemoCatalog"/>).
/// </summary>
internal sealed class DemoDataOptions
{
    /// <summary>The configuration section of the options.</summary>
    public const string SectionName = "DemoData";

    /// <summary>Gets or sets a value indicating whether the demo data is created; only in development.</summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the password of every demo user, kept in the user secrets, never in a file of the repository; it
    /// follows the password policy of the school.
    /// </summary>
    public string? Password { get; set; }

    /// <summary>
    /// Gets or sets the secret key of an authenticator app, in Base32, that every demo user of whom the school requires a
    /// code signs in with: the administrator and the managers. It is kept in the user secrets like the password, and added
    /// to the app on a phone once; without it these users connect an app of their own after the sign-ins the school leaves.
    /// </summary>
    public string? AuthenticatorKey { get; set; }

    /// <summary>
    /// Gets or sets the folder the demo kit is written to, with its cheat sheet and the files to try; by default the
    /// <c>demo</c> folder at the root of the repository, which Git ignores.
    /// </summary>
    public string? Folder { get; set; }
}
