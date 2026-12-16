namespace AutoElite.Application.Settings.UpdateSchoolProfile;

/// <summary>Applies the profile to the settings record, creating the record first if the school has none yet.</summary>
internal sealed class UpdateSchoolProfileCommandHandler(SchoolSettingsProvider settingsProvider)
    : ICommandHandler<UpdateSchoolProfileCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateSchoolProfileCommand command, CancellationToken cancellationToken)
    {
        var phoneResult = ContactDetails.CreateOptionalPhone(command.Phone);
        if (phoneResult.IsFailure)
            return phoneResult;

        var emailResult = ContactDetails.CreateOptionalEmail(command.Email);
        if (emailResult.IsFailure)
            return emailResult;

        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdateProfile(
            command.Name, command.Description, phoneResult.Value, emailResult.Value, command.TimeZoneId);
    }
}
