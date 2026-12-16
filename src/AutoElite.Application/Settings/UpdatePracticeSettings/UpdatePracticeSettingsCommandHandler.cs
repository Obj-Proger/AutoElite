namespace AutoElite.Application.Settings.UpdatePracticeSettings;

/// <summary>Applies the practice settings to the settings record, creating it first if the school has none yet.</summary>
internal sealed class UpdatePracticeSettingsCommandHandler(SchoolSettingsProvider settingsProvider)
    : ICommandHandler<UpdatePracticeSettingsCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdatePracticeSettingsCommand command, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);

        return settings.UpdatePractice(
            TimeSpan.FromMinutes(command.StudentCancellationNoticeMinutes),
            [.. (command.LessonReminderLeadTimeMinutes ?? []).Select(minutes => TimeSpan.FromMinutes(minutes))],
            command.QualityWindowSize,
            command.LowRatingThreshold);
    }
}
