namespace AutoElite.Application.Settings.UpdateSignInSettings;

/// <summary>Applies the sign-in rules to the settings record, creating it first if the school has none yet.</summary>
internal sealed class UpdateSignInSettingsCommandHandler(SchoolSettingsProvider settingsProvider)
    : ICommandHandler<UpdateSignInSettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateSignInSettingsCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdateSignIn(
            command.TwoFactorRoles ?? [],
            command.TwoFactorGraceSignIns,
            TimeSpan.FromDays(command.TrustedDeviceDays),
            command.MaxFailedSignIns,
            TimeSpan.FromMinutes(command.LockoutMinutes),
            TimeSpan.FromDays(command.SessionIdleDays),
            command.AccessLogRetentionYears);
    }
}
