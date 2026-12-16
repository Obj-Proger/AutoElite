namespace AutoElite.Application.Settings.GetSignInSettings;

/// <summary>Reads the sign-in rules, or the defaults if the school has no settings yet.</summary>
internal sealed class GetSignInSettingsQueryHandler(SchoolSettingsProvider settingsProvider)
    : IQueryHandler<GetSignInSettingsQuery, SignInSettingsDetails>
{
    /// <inheritdoc />
    public async Task<Result<SignInSettingsDetails>> Handle(GetSignInSettingsQuery query, CancellationToken cancellationToken) =>
        SignInSettingsDetails.From(await settingsProvider.GetAsync(cancellationToken));
}
