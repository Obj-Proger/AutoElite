namespace AutoElite.Application.Settings.GetExamSettings;

/// <summary>
/// Reads the section «Admission and exams». Any signed-in user may read it: the pages of students and staff give hints
/// by these rules.
/// </summary>
public sealed record GetExamSettingsQuery : IQuery<ExamSettingsDetails>;

/// <summary>Reads the rules, or the defaults if the school has no settings yet.</summary>
internal sealed class GetExamSettingsQueryHandler(SchoolSettingsProvider settingsProvider)
    : IQueryHandler<GetExamSettingsQuery, ExamSettingsDetails>
{
    /// <inheritdoc />
    public async Task<Result<ExamSettingsDetails>> Handle(GetExamSettingsQuery query, CancellationToken cancellationToken) =>
        ExamSettingsDetails.From(await settingsProvider.GetAsync(cancellationToken));
}
