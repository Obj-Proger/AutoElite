using AutoElite.Application.Settings;

namespace AutoElite.Application.StudentPaths;

/// <summary>
/// Works out a student's way to the licence with the school's rules, and stores the stage on the contract so that the
/// list of students can filter by it.
/// </summary>
internal sealed class StudentPaths(
    IStudentPathReader reader, SchoolSettingsProvider settingsProvider, LocalTimes localTimes, TimeProvider timeProvider)
{
    /// <summary>Works out the way of a contract on the current day of its branch.</summary>
    /// <param name="contract">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The way, the facts it was worked out from and the current day.</returns>
    public async Task<StudentPathEvaluation> EvaluateAsync(Contract contract, CancellationToken cancellationToken)
    {
        var settings = await settingsProvider.GetAsync(cancellationToken);
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var timeZone = await localTimes.GetTimeZoneAsync(contract.BranchId, cancellationToken);
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcNow, timeZone));
        var records = await reader.ReadAsync(contract, timeZone, utcNow, cancellationToken);
        var overdue = contract.OverdueOn(today);

        var facts = new StudentPathFacts(
            contract.Status,
            records.TheoryLessonsPlanned,
            records.TheoryLessonsAttended,
            contract.CompletedPracticeHours,
            records.PracticeHoursRequired,
            overdue,
            records.RecentPracticeTests,
            records.MedicalCertificate,
            contract.IsManuallyAdmitted,
            [.. records.InternalResults.Select(result => new InternalExamFact(result.Kind, result.Date, result.Passed))],
            contract.CertificateIssuedOn,
            records.StateAttempts);

        var path = StudentPathPolicy.Evaluate(facts, settings.AdmissionRules, settings.StateExamRules, today);

        return new StudentPathEvaluation(path, records, overdue, settings, today, utcNow);
    }

    /// <summary>
    /// Checks that the student may take the internal exam: admitted by the conditions or by hand, or the school lets
    /// students who are not admitted take it.
    /// </summary>
    /// <param name="contract">The contract.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>A failure if the student is not admitted and the school does not let such students take the exam.</returns>
    public async Task<Result> CheckAdmissionAsync(Contract contract, CancellationToken cancellationToken)
    {
        var evaluation = await EvaluateAsync(contract, cancellationToken);

        return evaluation.Path.Admission.IsAdmitted || evaluation.Settings.NotAdmittedPolicy == NotAdmittedPolicy.Warn
            ? Result.Success()
            : Result.Failure(ApplicationErrors.Exam.NotAdmitted);
    }

    /// <summary>Works out the way of a contract and stores its stage.</summary>
    /// <param name="contract">The contract, tracked by the unit of work.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The way worked out.</returns>
    public async Task<StudentPathEvaluation> RefreshAsync(Contract contract, CancellationToken cancellationToken)
    {
        var evaluation = await EvaluateAsync(contract, cancellationToken);
        contract.ApplyStage(evaluation.Path.Stage, evaluation.Path.Admission.IsAdmitted, evaluation.Today, evaluation.UtcNow);

        return evaluation;
    }
}

/// <summary>A student's way worked out, with what it was worked out from.</summary>
/// <param name="Path">The way.</param>
/// <param name="Records">The facts kept outside the contract.</param>
/// <param name="Overdue">What the contract has overdue.</param>
/// <param name="Settings">The school settings.</param>
/// <param name="Today">The current day of the branch.</param>
/// <param name="UtcNow">The current UTC time.</param>
internal sealed record StudentPathEvaluation(
    StudentPath Path, StudentPathRecords Records, OverdueDebt Overdue, SchoolSettings Settings, DateOnly Today, DateTime UtcNow);
