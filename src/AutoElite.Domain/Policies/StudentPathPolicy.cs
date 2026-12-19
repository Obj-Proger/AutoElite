using AutoElite.Domain.Entities;
using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Policies;

/// <summary>
/// Works out where a student is on the way to the licence, whether the student is admitted to the internal exam, and
/// the hints of the exam in the traffic police, from the facts of the training and the school's rules.
/// </summary>
/// <remarks>
/// The stage is the furthest one whose facts hold, so it goes back when a fact is corrected: a deleted exam result,
/// a revoked admission. The internal exam and the exam in the traffic police each have two parts, theory and driving.
/// </remarks>
public static class StudentPathPolicy
{
    /// <summary>Works out the student's way on a day.</summary>
    /// <param name="facts">The facts of the training.</param>
    /// <param name="admission">The school's conditions of admission.</param>
    /// <param name="stateExam">The school's rules of the exam in the traffic police.</param>
    /// <param name="today">The current day of the school.</param>
    /// <returns>The stage, the admission and the dates of the way.</returns>
    public static StudentPath Evaluate(StudentPathFacts facts, AdmissionRules admission, StateExamRules stateExam, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(facts);
        ArgumentNullException.ThrowIfNull(admission);
        ArgumentNullException.ThrowIfNull(stateExam);

        var checks = Checks(facts, admission, today);
        var meetsAll = checks.All(check => check.Met);
        var admitted = meetsAll || facts.ManuallyAdmitted;

        var internalTheory = FirstPass(facts.InternalResults, ExamKind.Theory);
        var internalPractice = FirstPass(facts.InternalResults, ExamKind.Practice);
        var internalStarted = facts.InternalResults.Count == 0 ? (DateOnly?)null : facts.InternalResults.Min(result => result.Date);
        var internalPassed = internalTheory is { } theoryOn && internalPractice is { } practiceOn ? Later(theoryOn, practiceOn) : (DateOnly?)null;

        var stateTheory = StatePart(facts.StateAttempts, ExamKind.Theory, stateExam, today);
        var statePractice = StatePart(facts.StateAttempts, ExamKind.Practice, stateExam, today);
        var stateStarted = facts.StateAttempts.Count == 0 ? (DateOnly?)null : facts.StateAttempts.Min(attempt => attempt.TakenOn);
        var licensed = stateTheory.PassedOn is { } stateTheoryOn && statePractice.PassedOn is { } statePracticeOn
            ? Later(stateTheoryOn, statePracticeOn)
            : (DateOnly?)null;

        var stage = facts.Status == ContractStatus.Terminated ? StudentStage.Terminated
            : licensed is not null ? StudentStage.Licensed
            : stateStarted is not null ? StudentStage.StateExam
            : facts.CertificateIssuedOn is not null ? StudentStage.Certified
            : internalPassed is not null ? StudentStage.InternalExamPassed
            : internalStarted is not null ? StudentStage.InternalExam
            : admitted ? StudentStage.Admitted
            : StudentStage.Learning;

        // The driving part counts a passed theory part only while it is valid.
        DateOnly? theoryValidUntil = stateTheory.PassedOn is { } passedOn && statePractice.PassedOn is null
            ? passedOn.AddMonths(stateExam.TheoryValidMonths)
            : null;

        return new StudentPath(
            stage,
            new AdmissionStatus(admitted, meetsAll, facts.ManuallyAdmitted, checks),
            new InternalExamProgress(internalStarted, internalTheory, internalPractice, internalPassed),
            new StateExamProgress(stateStarted, stateTheory, statePractice, licensed, theoryValidUntil));
    }

    /// <summary>
    /// Tells whether a retake of a part of the internal exam is charged: the attempts beyond the first one and the free
    /// retakes are.
    /// </summary>
    /// <param name="earlierAttempts">How many attempts at the same part the student has already made.</param>
    /// <param name="freeRetakes">How many retakes the school gives free.</param>
    /// <returns><see langword="true"/> if the attempt is a paid retake.</returns>
    public static bool IsPaidRetake(int earlierAttempts, int freeRetakes) => earlierAttempts > Math.Max(0, freeRetakes);

    private static List<AdmissionCheck> Checks(StudentPathFacts facts, AdmissionRules rules, DateOnly today)
    {
        var checks = new List<AdmissionCheck>(5);

        if (rules.RequireTheory)
        {
            var required = (int)Math.Ceiling(facts.TheoryLessonsPlanned * rules.TheoryPercent / 100m);
            var met = facts.TheoryLessonsPlanned > 0 && facts.TheoryLessonsAttended >= required;
            checks.Add(new AdmissionCheck(AdmissionCriterion.Theory, met, facts.TheoryLessonsAttended, required));
        }

        if (rules.RequirePracticeHours)
        {
            checks.Add(new AdmissionCheck(
                AdmissionCriterion.PracticeHours,
                facts.PracticeHoursDone >= facts.PracticeHoursRequired,
                facts.PracticeHoursDone,
                facts.PracticeHoursRequired));
        }

        if (rules.RequireNoDebt)
            checks.Add(new AdmissionCheck(AdmissionCriterion.Payments, !facts.Overdue.IsOverdue, facts.Overdue.Amount.Amount, 0m));

        if (rules.RequireTests)
        {
            var last = facts.RecentPracticeTests.Take(rules.TestCount).ToList();
            var passed = last.Count(isPassed => isPassed);
            checks.Add(new AdmissionCheck(AdmissionCriterion.PracticeTests, passed == rules.TestCount, passed, rules.TestCount));
        }

        if (rules.RequireMedicalCertificate)
        {
            var valid = facts.MedicalCertificate?.IsValidOn(today) == true;
            checks.Add(new AdmissionCheck(AdmissionCriterion.MedicalCertificate, valid, valid ? 1 : 0, 1));
        }

        return checks;
    }

    private static DateOnly? FirstPass(IReadOnlyList<InternalExamFact> results, ExamKind kind) =>
        results.Where(result => result.Kind == kind && result.Passed).Select(result => (DateOnly?)result.Date).Min();

    private static StateExamPartProgress StatePart(
        IReadOnlyList<StateExamFact> attempts, ExamKind part, StateExamRules rules, DateOnly today)
    {
        var ofPart = attempts.Where(attempt => attempt.Part == part).OrderBy(attempt => attempt.TakenOn).ToList();
        var taken = ofPart.Where(attempt => attempt.Outcome != StateExamOutcome.Planned).ToList();
        var passedOn = taken.Where(attempt => attempt.Outcome == StateExamOutcome.Passed).Select(attempt => (DateOnly?)attempt.TakenOn).Min();
        var planned = ofPart.Where(attempt => attempt.Outcome == StateExamOutcome.Planned && attempt.TakenOn >= today)
            .Select(attempt => (DateOnly?)attempt.TakenOn)
            .Min();

        // A student who did not come is treated as failed, as the traffic police do.
        var failuresInRow = 0;
        for (var index = taken.Count - 1; index >= 0 && taken[index].Outcome != StateExamOutcome.Passed; index--)
            failuresInRow++;

        DateOnly? nextNotBefore = null;
        if (passedOn is null && failuresInRow > 0)
        {
            var lastOn = taken[^1].TakenOn;
            nextNotBefore = rules.LongRetakeMonths > 0 && failuresInRow >= rules.LongRetakeAfterFailures
                ? lastOn.AddMonths(rules.LongRetakeMonths)
                : lastOn.AddDays(rules.RetakeDays);
        }

        return new StateExamPartProgress(taken.Count, passedOn, failuresInRow, planned, nextNotBefore);
    }

    private static DateOnly Later(DateOnly first, DateOnly second) => first > second ? first : second;
}

/// <summary>The facts of a student's training that the way to the licence is worked out from.</summary>
/// <param name="Status">The status of the contract.</param>
/// <param name="TheoryLessonsPlanned">
/// The academic hours of the curriculum, or, for a course without planned hours, the theory lessons of the student's group
/// that are not cancelled, held or ahead.
/// </param>
/// <param name="TheoryLessonsAttended">The hours that count for the student, or the theory lessons the student attended.</param>
/// <param name="PracticeHoursDone">The practice hours the student drove.</param>
/// <param name="PracticeHoursRequired">The practice hours of the course.</param>
/// <param name="Overdue">What the contract has overdue.</param>
/// <param name="RecentPracticeTests">Whether each finished practice test was passed, the newest first.</param>
/// <param name="MedicalCertificate">The student's medical certificate, if recorded.</param>
/// <param name="ManuallyAdmitted">Whether the student was admitted to the internal exam by hand.</param>
/// <param name="InternalResults">The results of the internal exam.</param>
/// <param name="CertificateIssuedOn">The day the certificate of completed training was issued, if it was.</param>
/// <param name="StateAttempts">The confirmed attempts at the exam in the traffic police.</param>
public sealed record StudentPathFacts(
    ContractStatus Status,
    int TheoryLessonsPlanned,
    int TheoryLessonsAttended,
    decimal PracticeHoursDone,
    int PracticeHoursRequired,
    OverdueDebt Overdue,
    IReadOnlyList<bool> RecentPracticeTests,
    MedicalCertificate? MedicalCertificate,
    bool ManuallyAdmitted,
    IReadOnlyList<InternalExamFact> InternalResults,
    DateOnly? CertificateIssuedOn,
    IReadOnlyList<StateExamFact> StateAttempts);

/// <summary>A result of a part of the internal exam.</summary>
/// <param name="Kind">The part.</param>
/// <param name="Date">The day of the exam.</param>
/// <param name="Passed">Whether the student passed.</param>
public sealed record InternalExamFact(ExamKind Kind, DateOnly Date, bool Passed);

/// <summary>A confirmed attempt at a part of the exam in the traffic police.</summary>
/// <param name="Part">The part.</param>
/// <param name="Outcome">The outcome, or that it is booked.</param>
/// <param name="TakenOn">The day of the attempt.</param>
public sealed record StateExamFact(ExamKind Part, StateExamOutcome Outcome, DateOnly TakenOn);

/// <summary>Where a student is on the way to the licence.</summary>
/// <param name="Stage">The stage.</param>
/// <param name="Admission">The admission to the internal exam.</param>
/// <param name="InternalExam">The progress of the internal exam.</param>
/// <param name="StateExam">The progress of the exam in the traffic police.</param>
public sealed record StudentPath(
    StudentStage Stage, AdmissionStatus Admission, InternalExamProgress InternalExam, StateExamProgress StateExam);

/// <summary>The admission of a student to the internal exam.</summary>
/// <param name="IsAdmitted">Whether the student is admitted: meets every condition, or was admitted by hand.</param>
/// <param name="MeetsConditions">Whether the student meets every condition the school switched on.</param>
/// <param name="IsManual">Whether the student was admitted by hand.</param>
/// <param name="Checks">Each condition the school switched on, and whether it is met.</param>
public sealed record AdmissionStatus(bool IsAdmitted, bool MeetsConditions, bool IsManual, IReadOnlyList<AdmissionCheck> Checks)
{
    /// <summary>Gets the conditions not met.</summary>
    public IEnumerable<AdmissionCheck> Unmet => Checks.Where(check => !check.Met);
}

/// <summary>A condition of admission and how the student stands with it.</summary>
/// <param name="Criterion">The condition.</param>
/// <param name="Met">Whether it is met.</param>
/// <param name="Actual">
/// Where the student is: lessons attended, hours driven, the amount overdue, tests passed, or 1 for a valid certificate.
/// </param>
/// <param name="Required">What the condition asks: lessons, hours, 0 overdue, tests, or 1 certificate.</param>
public sealed record AdmissionCheck(AdmissionCriterion Criterion, bool Met, decimal Actual, decimal Required);

/// <summary>The progress of the internal exam.</summary>
/// <param name="StartedOn">The day of the first result, if any.</param>
/// <param name="TheoryPassedOn">The day the theory part was passed, if it was.</param>
/// <param name="PracticePassedOn">The day the driving part was passed, if it was.</param>
/// <param name="PassedOn">The day both parts were passed, if they were.</param>
public sealed record InternalExamProgress(DateOnly? StartedOn, DateOnly? TheoryPassedOn, DateOnly? PracticePassedOn, DateOnly? PassedOn);

/// <summary>The progress of the exam in the traffic police.</summary>
/// <param name="StartedOn">The day of the first attempt, booked or taken, if any.</param>
/// <param name="Theory">The theory part.</param>
/// <param name="Practice">The driving part.</param>
/// <param name="LicensedOn">The day both parts were passed, if they were.</param>
/// <param name="TheoryValidUntil">The last day a passed theory part counts for the driving part, while that is not passed.</param>
public sealed record StateExamProgress(
    DateOnly? StartedOn, StateExamPartProgress Theory, StateExamPartProgress Practice, DateOnly? LicensedOn, DateOnly? TheoryValidUntil);

/// <summary>The progress of a part of the exam in the traffic police.</summary>
/// <param name="Attempts">How many attempts were taken, not counting booked ones.</param>
/// <param name="PassedOn">The day the part was passed, if it was.</param>
/// <param name="FailuresInRow">How many of the last attempts in a row were failed or missed.</param>
/// <param name="PlannedOn">The day of the next booked attempt, if any.</param>
/// <param name="NextNotBefore">The first day the next attempt may be taken after a failure, by the rules.</param>
public sealed record StateExamPartProgress(int Attempts, DateOnly? PassedOn, int FailuresInRow, DateOnly? PlannedOn, DateOnly? NextNotBefore);
