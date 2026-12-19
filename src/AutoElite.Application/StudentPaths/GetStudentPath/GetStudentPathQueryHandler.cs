using AutoElite.Application.Users;

namespace AutoElite.Application.StudentPaths.GetStudentPath;

/// <summary>Works out the way with the school's current rules and adds the names of the people in it.</summary>
internal sealed class GetStudentPathQueryHandler(
    StudentPathAccess access,
    StudentPaths paths,
    IStateExamAttemptRepository attemptRepository,
    IStudentPathReader reader,
    IUserRepository userRepository) : IQueryHandler<GetStudentPathQuery, StudentPathDetails>
{
    /// <inheritdoc />
    public async Task<Result<StudentPathDetails>> Handle(GetStudentPathQuery query, CancellationToken cancellationToken)
    {
        var loadResult = await access.LoadAsync(query.ContractId, cancellationToken);
        if (loadResult.IsFailure)
            return Result.Failure<StudentPathDetails>(loadResult.Error);

        var contract = loadResult.Value;
        var evaluation = await paths.EvaluateAsync(contract, cancellationToken);
        var attempts = await attemptRepository.GetOfContractAsync(contract.Id, cancellationToken);
        var names = await NamesAsync(contract, attempts, cancellationToken);
        var suggested = contract.HasCertificate ? null : await reader.SuggestCertificateNumberAsync(cancellationToken);

        return Build(contract, evaluation, attempts, names, suggested);
    }

    /// <summary>Puts the way together from the contract, the evaluation and the attempts.</summary>
    internal static StudentPathDetails Build(
        Contract contract,
        StudentPathEvaluation evaluation,
        IReadOnlyList<StateExamAttempt> attempts,
        IReadOnlyDictionary<Guid, string> names,
        string? suggestedCertificateNumber)
    {
        var (path, records, settings) = (evaluation.Path, evaluation.Records, evaluation.Settings);

        StudentPathStep[] steps =
        [
            new(StudentStage.Learning, contract.StartDate),
            new(StudentStage.Admitted, contract.AdmittedOn ?? (path.Admission.IsAdmitted ? evaluation.Today : null)),
            new(StudentStage.InternalExam, path.InternalExam.StartedOn),
            new(StudentStage.InternalExamPassed, path.InternalExam.PassedOn),
            new(StudentStage.Certified, contract.CertificateIssuedOn),
            new(StudentStage.StateExam, path.StateExam.StartedOn),
            new(StudentStage.Licensed, path.StateExam.LicensedOn),
        ];

        var manual = contract.IsManuallyAdmitted
            ? new ManualAdmissionDetails(
                contract.ManualAdmissionReason!, NameOf(names, contract.ManuallyAdmittedBy), contract.ManuallyAdmittedAtUtc!.Value)
            : null;
        var admission = new AdmissionDetails(
            path.Admission.IsAdmitted,
            path.Admission.MeetsConditions,
            path.Admission.Checks,
            records.TheoryLessonsHeld,
            records.PracticeHoursBooked,
            evaluation.Overdue.Days,
            evaluation.Overdue.Amount.Currency.Code,
            manual,
            records.TheoryInHours);

        var internalResults = new List<InternalExamAttempt>(records.InternalResults.Count);
        foreach (var group in records.InternalResults.GroupBy(result => result.Kind))
        {
            var number = 0;
            foreach (var result in group)
            {
                number++;
                internalResults.Add(new InternalExamAttempt(
                    result.ExamId, result.Kind, result.Date, result.Passed, result.Score, number,
                    StudentPathPolicy.IsPaidRetake(number - 1, settings.FreeExamRetakes)));
            }
        }

        var attemptItems = new List<StateExamAttemptItem>(attempts.Count);
        var taken = new Dictionary<ExamKind, int>();
        foreach (var attempt in attempts.OrderBy(attempt => attempt.TakenOn).ThenBy(attempt => attempt.TakenAt).ThenBy(attempt => attempt.Id))
        {
            // A booked attempt has the number it will have when taken; only taken attempts move the count on.
            var number = taken.GetValueOrDefault(attempt.Part) + 1;
            if (attempt.Outcome != StateExamOutcome.Planned)
                taken[attempt.Part] = number;

            attemptItems.Add(new StateExamAttemptItem(
                attempt.Id, attempt.Part, attempt.Outcome, attempt.TakenOn, attempt.TakenAt, attempt.Score, attempt.Office, number,
                attempt.ReportedByStudent, attempt.IsConfirmed,
                attempt.ReportedByStudent ? NameOf(names, attempt.ConfirmedBy) : null));
        }

        var medical = records.MedicalCertificate is { } certificate
            ? new MedicalCertificateDetails(
                certificate.Number, certificate.Categories, certificate.IssuedOn, certificate.ValidUntil, certificate.DocumentId,
                certificate.ValidUntil.DayNumber - evaluation.Today.DayNumber)
            : null;
        var issued = contract.HasCertificate
            ? new CertificateDetails(contract.CertificateNumber!, contract.CertificateIssuedOn!.Value, NameOf(names, contract.CertificateIssuedBy))
            : null;

        return new StudentPathDetails(
            contract.Id,
            contract.StudentId,
            contract.Number,
            contract.Status,
            path.Stage,
            steps,
            admission,
            new InternalExamDetails(
                path.InternalExam.TheoryPassedOn, path.InternalExam.PracticePassedOn, [.. internalResults.OrderBy(result => result.Date)]),
            new StateExamPathDetails(path.StateExam, attemptItems),
            medical,
            issued,
            new StudentPathRulesDetails(
                settings.NotAdmittedPolicy,
                settings.FreeExamRetakes,
                settings.ContractCompletion,
                settings.StudentsMayReportStateExam,
                settings.StateExamRules,
                settings.MedicalCertificateReminderDays,
                suggestedCertificateNumber));
    }

    private static string? NameOf(IReadOnlyDictionary<Guid, string> names, Guid? userId) =>
        userId is { } id && names.TryGetValue(id, out var name) ? name : null;

    private async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(
        Contract contract, IReadOnlyList<StateExamAttempt> attempts, CancellationToken cancellationToken)
    {
        Guid[] ids =
        [
            .. new[] { contract.ManuallyAdmittedBy, contract.CertificateIssuedBy }
                .Concat(attempts.Select(attempt => attempt.ConfirmedBy))
                .OfType<Guid>()
                .Distinct()
        ];
        if (ids.Length == 0)
            return new Dictionary<Guid, string>();

        var users = await userRepository.GetByIdsAsync(ids, cancellationToken);

        return users.ToDictionary(user => user.Id, user => user.FullName.ToString());
    }
}
