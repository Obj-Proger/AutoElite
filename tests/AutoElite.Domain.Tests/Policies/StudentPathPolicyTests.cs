namespace AutoElite.Domain.Tests.Policies;

/// <summary>Tests of the student's way to the licence: the stage, the admission and the hints of the traffic police.</summary>
public class StudentPathPolicyTests
{
    private static readonly DateOnly _today = new(2027, 2, 1);
    private static readonly Currency _rub = Currency.Create("RUB").Value;

    private static StudentPathFacts Facts(
        ContractStatus status = ContractStatus.Active,
        int planned = 24,
        int attended = 24,
        decimal hours = 56m,
        decimal overdue = 0m,
        bool[]? tests = null,
        MedicalCertificate? certificate = null,
        bool manual = false,
        InternalExamFact[]? results = null,
        DateOnly? issuedOn = null,
        StateExamFact[]? attempts = null) =>
        new(
            status, planned, attended, hours, 56, new OverdueDebt(Money.Create(overdue, _rub).Value, overdue > 0 ? 3 : 0),
            tests ?? [true, true, true], certificate, manual, results ?? [], issuedOn, attempts ?? []);

    private static StudentPath Evaluate(StudentPathFacts facts, AdmissionRules? rules = null) =>
        StudentPathPolicy.Evaluate(facts, rules ?? AdmissionRules.Default, StateExamRules.Default, _today);

    [Fact]
    public void Evaluate_AllConditionsMet_Admitted()
    {
        var path = Evaluate(Facts());

        path.Stage.Should().Be(StudentStage.Admitted);
        path.Admission.IsAdmitted.Should().BeTrue();
        path.Admission.MeetsConditions.Should().BeTrue();
        path.Admission.Checks.Select(check => check.Criterion).Should().Equal(
            AdmissionCriterion.Theory, AdmissionCriterion.PracticeHours, AdmissionCriterion.Payments, AdmissionCriterion.PracticeTests);
    }

    [Fact]
    public void Evaluate_HoursAndDebtMissing_LearningWithTwoUnmetConditions()
    {
        var path = Evaluate(Facts(hours: 48m, overdue: 21120m));

        path.Stage.Should().Be(StudentStage.Learning);
        path.Admission.IsAdmitted.Should().BeFalse();
        path.Admission.Unmet.Select(check => check.Criterion).Should().Equal(AdmissionCriterion.PracticeHours, AdmissionCriterion.Payments);
        path.Admission.Unmet.First().Actual.Should().Be(48m);
        path.Admission.Unmet.First().Required.Should().Be(56m);
    }

    [Fact]
    public void Evaluate_ManualAdmission_AdmittedThoughConditionsUnmet()
    {
        var path = Evaluate(Facts(hours: 10m, manual: true));

        path.Stage.Should().Be(StudentStage.Admitted);
        path.Admission.IsAdmitted.Should().BeTrue();
        path.Admission.MeetsConditions.Should().BeFalse();
        path.Admission.IsManual.Should().BeTrue();
    }

    [Theory]
    [InlineData(24, 23, 100, false)]
    [InlineData(24, 22, 90, true)]
    [InlineData(24, 21, 90, false)]
    [InlineData(0, 0, 100, false)]
    public void Evaluate_TheoryShare_RoundsTheRequiredLessonsUp(int planned, int attended, int percent, bool met)
    {
        var rules = AdmissionRules.Default with { TheoryPercent = percent };

        var path = Evaluate(Facts(planned: planned, attended: attended), rules);

        path.Admission.Checks.Single(check => check.Criterion == AdmissionCriterion.Theory).Met.Should().Be(met);
    }

    [Fact]
    public void Evaluate_LastTestFailedOrTooFewTests_TestsNotMet()
    {
        Evaluate(Facts(tests: [false, true, true, true])).Admission.IsAdmitted.Should().BeFalse();
        Evaluate(Facts(tests: [true, true])).Admission.IsAdmitted.Should().BeFalse();
        Evaluate(Facts(tests: [true, true, true, false])).Admission.IsAdmitted.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_MedicalCertificateRequired_NeedsOneValidToday()
    {
        var rules = AdmissionRules.Default with { RequireMedicalCertificate = true };
        var expired = MedicalCertificate.Create("1", "B", new DateOnly(2025, 1, 10), new DateOnly(2026, 1, 10), null, _today).Value;
        var valid = MedicalCertificate.Create("2", "B", new DateOnly(2026, 6, 1), new DateOnly(2027, 6, 1), null, _today).Value;

        Evaluate(Facts(), rules).Admission.IsAdmitted.Should().BeFalse();
        Evaluate(Facts(certificate: expired), rules).Admission.IsAdmitted.Should().BeFalse();
        Evaluate(Facts(certificate: valid), rules).Admission.IsAdmitted.Should().BeTrue();
    }

    [Fact]
    public void Evaluate_NoConditionsSwitchedOn_Admitted()
    {
        var rules = new AdmissionRules(false, 100, false, false, false, 3, false);

        Evaluate(Facts(planned: 0, attended: 0, hours: 0m, overdue: 5m, tests: []), rules).Stage.Should().Be(StudentStage.Admitted);
    }

    [Fact]
    public void Evaluate_InternalResults_MoveThroughTheExamStages()
    {
        var theoryOn = new DateOnly(2026, 12, 12);
        var practiceOn = new DateOnly(2026, 12, 23);

        Evaluate(Facts(results: [new(ExamKind.Theory, theoryOn, true)])).Stage.Should().Be(StudentStage.InternalExam);

        var passed = Evaluate(Facts(results: [new(ExamKind.Theory, theoryOn, true), new(ExamKind.Practice, practiceOn, true)]));
        passed.Stage.Should().Be(StudentStage.InternalExamPassed);
        passed.InternalExam.Should().Be(new InternalExamProgress(theoryOn, theoryOn, practiceOn, practiceOn));

        Evaluate(Facts(results: [new(ExamKind.Theory, theoryOn, true), new(ExamKind.Practice, practiceOn, false)]))
            .Stage.Should().Be(StudentStage.InternalExam);
    }

    [Fact]
    public void Evaluate_CertificateAndStateAttempts_MoveToTheLicence()
    {
        var results = new InternalExamFact[] { new(ExamKind.Theory, new(2026, 12, 12), true), new(ExamKind.Practice, new(2026, 12, 23), true) };
        var issuedOn = new DateOnly(2026, 12, 25);

        Evaluate(Facts(ContractStatus.Completed, results: results, issuedOn: issuedOn)).Stage.Should().Be(StudentStage.Certified);

        var theory = new StateExamFact(ExamKind.Theory, StateExamOutcome.Passed, new DateOnly(2027, 1, 15));
        var exam = Evaluate(Facts(ContractStatus.Completed, results: results, issuedOn: issuedOn, attempts: [theory]));
        exam.Stage.Should().Be(StudentStage.StateExam);
        exam.StateExam.TheoryValidUntil.Should().Be(new DateOnly(2027, 7, 15));

        var practice = new StateExamFact(ExamKind.Practice, StateExamOutcome.Passed, new DateOnly(2027, 2, 8));
        var licensed = Evaluate(Facts(ContractStatus.Completed, results: results, issuedOn: issuedOn, attempts: [theory, practice]));
        licensed.Stage.Should().Be(StudentStage.Licensed);
        licensed.StateExam.LicensedOn.Should().Be(new DateOnly(2027, 2, 8));
        licensed.StateExam.TheoryValidUntil.Should().BeNull();
    }

    [Fact]
    public void Evaluate_Terminated_TerminatedWhateverTheFacts()
    {
        Evaluate(Facts(ContractStatus.Terminated)).Stage.Should().Be(StudentStage.Terminated);
    }

    [Fact]
    public void Evaluate_StateFailure_NextAttemptAfterTheRetakeDays()
    {
        var failed = new StateExamFact(ExamKind.Practice, StateExamOutcome.Failed, new DateOnly(2027, 1, 29));
        var planned = new StateExamFact(ExamKind.Practice, StateExamOutcome.Planned, new DateOnly(2027, 2, 8));

        var practice = Evaluate(Facts(attempts: [failed, planned])).StateExam.Practice;

        practice.Attempts.Should().Be(1);
        practice.FailuresInRow.Should().Be(1);
        practice.NextNotBefore.Should().Be(new DateOnly(2027, 2, 5));
        practice.PlannedOn.Should().Be(new DateOnly(2027, 2, 8));
    }

    [Fact]
    public void Evaluate_ThirdFailureInRow_LongWait()
    {
        StateExamFact[] attempts =
        [
            new(ExamKind.Practice, StateExamOutcome.Failed, new DateOnly(2026, 11, 1)),
            new(ExamKind.Practice, StateExamOutcome.NoShow, new DateOnly(2026, 12, 1)),
            new(ExamKind.Practice, StateExamOutcome.Failed, new DateOnly(2027, 1, 10)),
        ];

        var practice = Evaluate(Facts(attempts: attempts)).StateExam.Practice;

        practice.FailuresInRow.Should().Be(3);
        practice.NextNotBefore.Should().Be(new DateOnly(2027, 7, 10));
    }

    [Theory]
    [InlineData(0, 1, false)]
    [InlineData(1, 1, false)]
    [InlineData(2, 1, true)]
    [InlineData(1, 0, true)]
    public void IsPaidRetake_CountsBeyondTheFreeRetakes(int earlier, int free, bool paid)
    {
        StudentPathPolicy.IsPaidRetake(earlier, free).Should().Be(paid);
    }
}
