using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Contracts;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AutoElite.Infrastructure.Tests.Persistence;

/// <summary>
/// Checks that the student's way survives a round trip through the database (the stage, the admission by hand, the
/// certificate of training, the medical certificate and the attempts in the traffic police) and what the reader of the
/// way and the list of contracts make of it.
/// </summary>
public sealed class StudentPathPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _now = FixedClock.Default.UtcNow;

    private static readonly DateOnly _today = DateOnly.FromDateTime(_now);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    private static MedicalCertificate Certificate(DateOnly validUntil) =>
        MedicalCertificate.Create("77 АБ 123456", "B", new DateOnly(2026, 1, 20), validUntil, null, _today).Value;

    private static StateExamAttempt Attempt(
        Contract contract, Guid recordedBy, ExamKind part, StateExamOutcome outcome, bool byStudent)
    {
        int? score = outcome == StateExamOutcome.NoShow ? null : 2;
        var details = new StateExamDetails(part, outcome, _today.AddDays(-1), new TimeOnly(10, 30), score, "МРЭО №3");

        return StateExamAttempt.Record(contract, details, recordedBy, byStudent, _today, _now).Value;
    }

    [Fact]
    public async Task Save_ThePath_KeepsTheStageTheAdmissionTheCertificatesAndTheAttempts()
    {
        var manager = TrainingRecords.Person("Сидорова", "Анна", null);
        var student = TrainingRecords.Person("Ершов");
        var course = TrainingRecords.NewCourse();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        student.SetMedicalCertificate(Certificate(new DateOnly(2027, 1, 20))).IsSuccess.Should().BeTrue();
        contract.AdmitManually("Сдал теорию в другой школе", manager.Id, _now).IsSuccess.Should().BeTrue();
        contract.ApplyStage(StudentStage.Admitted, true, _today, _now).Should().BeTrue();
        var number = "C-" + Guid.NewGuid().ToString("N")[..12];
        contract.IssueCertificate(number, _today, true, ContractCompletionMode.Manual, manager.Id, _today, _now)
            .IsSuccess.Should().BeTrue();
        var attempt = Attempt(contract, student.Id, ExamKind.Theory, StateExamOutcome.Passed, byStudent: true);
        await SaveAsync(manager, student, course, contract, attempt);

        await using var context = database.CreateContext();
        var loaded = await context.Set<Contract>().SingleAsync(found => found.Id == contract.Id, CancellationToken);
        var loadedStudent = await context.Set<User>().SingleAsync(found => found.Id == student.Id, CancellationToken);
        var attempts = await new StateExamAttemptRepository(context).GetOfContractAsync(contract.Id, CancellationToken);

        loaded.Stage.Should().Be(StudentStage.Admitted);
        loaded.AdmittedOn.Should().Be(_today);
        loaded.IsManuallyAdmitted.Should().BeTrue();
        loaded.ManualAdmissionReason.Should().Be("Сдал теорию в другой школе");
        loaded.ManuallyAdmittedBy.Should().Be(manager.Id);
        loaded.CertificateNumber.Should().Be(number);
        loaded.CertificateIssuedOn.Should().Be(_today);
        loaded.CertificateIssuedBy.Should().Be(manager.Id);
        loadedStudent.MedicalCertificate.Should().Be(Certificate(new DateOnly(2027, 1, 20)));
        var loadedAttempt = attempts.Should().ContainSingle().Which;
        loadedAttempt.Part.Should().Be(ExamKind.Theory);
        loadedAttempt.Outcome.Should().Be(StateExamOutcome.Passed);
        loadedAttempt.TakenAt.Should().Be(new TimeOnly(10, 30));
        loadedAttempt.Office.Should().Be("МРЭО №3");
        loadedAttempt.ReportedByStudent.Should().BeTrue();
        loadedAttempt.IsConfirmed.Should().BeFalse();
    }

    [Fact]
    public async Task Save_ACertificateNumberTakenByAnotherContract_IsRefusedByTheDatabase()
    {
        var student = TrainingRecords.Person("Зуев");
        var course = TrainingRecords.NewCourse();
        var first = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var second = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var number = "D-" + Guid.NewGuid().ToString("N")[..12];
        foreach (var contract in new[] { first, second })
        {
            contract.IssueCertificate(number, _today, true, ContractCompletionMode.Manual, student.Id, _today, _now)
                .IsSuccess.Should().BeTrue();
        }

        var saving = () => SaveAsync(student, course, first, second);

        await saving.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task Read_TakesTheMedicalCertificateAndOnlyConfirmedAttemptsIncludingTheOnesNotSavedYet()
    {
        var manager = TrainingRecords.Person("Фомина", "Анна", null);
        var student = TrainingRecords.Person("Лапин");
        var course = TrainingRecords.NewCourse();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        student.SetMedicalCertificate(Certificate(new DateOnly(2027, 1, 20))).IsSuccess.Should().BeTrue();
        var confirmed = Attempt(contract, manager.Id, ExamKind.Theory, StateExamOutcome.Failed, byStudent: false);
        var reported = Attempt(contract, student.Id, ExamKind.Theory, StateExamOutcome.Passed, byStudent: true);
        await SaveAsync(manager, student, course, contract, confirmed, reported);

        await using var context = database.CreateContext();
        var tracked = await context.Set<Contract>().SingleAsync(found => found.Id == contract.Id, CancellationToken);
        context.Add(Attempt(tracked, manager.Id, ExamKind.Practice, StateExamOutcome.NoShow, byStudent: false));
        var records = await new StudentPathReader(context).ReadAsync(tracked, TimeZoneInfo.Utc, _now, CancellationToken);

        records.MedicalCertificate!.ValidUntil.Should().Be(new DateOnly(2027, 1, 20));
        records.PracticeHoursRequired.Should().Be(course.PracticeHours);
        records.TheoryLessonsPlanned.Should().Be(0, "the student is in no group");
        records.StateAttempts.Select(fact => (fact.Part, fact.Outcome)).Should().BeEquivalentTo(
            [(ExamKind.Theory, StateExamOutcome.Failed), (ExamKind.Practice, StateExamOutcome.NoShow)]);
    }

    [Fact]
    public async Task SuggestCertificateNumber_GivesTheNextAfterTheGreatestNumberOfDigits()
    {
        await using (var context = database.CreateContext())
        {
            var suggested = await new StudentPathReader(context).SuggestCertificateNumberAsync(CancellationToken);
            var student = TrainingRecords.Person("Орехов");
            var course = TrainingRecords.NewCourse();
            var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
            contract.IssueCertificate(suggested, _today, true, ContractCompletionMode.Manual, student.Id, _today, _now)
                .IsSuccess.Should().BeTrue();
            await SaveAsync(student, course, contract);

            suggested.Should().MatchRegex("^[0-9]{6,}$");
            var reader = new StudentPathReader(context);
            var next = await reader.SuggestCertificateNumberAsync(CancellationToken);
            long.Parse(next, System.Globalization.CultureInfo.InvariantCulture)
                .Should().Be(long.Parse(suggested, System.Globalization.CultureInfo.InvariantCulture) + 1);
            (await reader.CertificateNumberTakenAsync(suggested, Guid.CreateVersion7(), CancellationToken)).Should().BeTrue();
            (await reader.CertificateNumberTakenAsync(suggested, contract.Id, CancellationToken)).Should().BeFalse();
        }
    }

    [Fact]
    public async Task StudentsWithMedicalCertificateEnding_AreThoseWithAnActiveContractAndTheEndInTheWindow()
    {
        var course = TrainingRecords.NewCourse();
        var ending = TrainingRecords.Person("Котов");
        var later = TrainingRecords.Person("Рыбин");
        var closed = TrainingRecords.Person("Марков");
        ending.SetMedicalCertificate(Certificate(_today.AddDays(10))).IsSuccess.Should().BeTrue();
        later.SetMedicalCertificate(Certificate(_today.AddDays(200))).IsSuccess.Should().BeTrue();
        closed.SetMedicalCertificate(Certificate(_today.AddDays(5))).IsSuccess.Should().BeTrue();
        var closedContract = TrainingRecords.NewContract(TrainingRecords.Number(), closed, course);
        closedContract.Terminate("Переезд", _today, _now).IsSuccess.Should().BeTrue();
        await SaveAsync(
            course, ending, later, closed, TrainingRecords.NewContract(TrainingRecords.Number(), ending, course),
            TrainingRecords.NewContract(TrainingRecords.Number(), later, course), closedContract);

        await using var context = database.CreateContext();
        var found = await new StudentPathReader(context)
            .GetStudentsWithMedicalCertificateEndingAsync(_today.AddDays(30), CancellationToken);

        found.Should().Contain(ending.Id).And.NotContain([later.Id, closed.Id]);
    }

    [Fact]
    public async Task ContractQueries_FilterAndCountByStageAndMedicalCertificate()
    {
        var course = TrainingRecords.NewCourse();
        var learning = TrainingRecords.Person("Белов");
        var admitted = TrainingRecords.Person("Чернов");
        var learningContract = TrainingRecords.NewContract(TrainingRecords.Number(), learning, course);
        var admittedContract = TrainingRecords.NewContract(TrainingRecords.Number(), admitted, course);
        admittedContract.ApplyStage(StudentStage.Admitted, true, _today, _now).Should().BeTrue();
        admitted.SetMedicalCertificate(Certificate(_today.AddDays(10))).IsSuccess.Should().BeTrue();
        var report = Attempt(admittedContract, admitted.Id, ExamKind.Theory, StateExamOutcome.Passed, byStudent: true);
        await SaveAsync(course, learning, admitted, learningContract, admittedContract, report);

        await using var context = database.CreateContext();
        var queries = new ContractQueries(context);
        var filter = new ContractListFilter(null, null, course.Id, null, null, null);

        var counts = await queries.GetStageCountsAsync(filter, DataScope.SchoolWide, _today.AddDays(30), CancellationToken);
        var admittedOnly = await queries.GetListAsync(
            filter with { Stage = StudentStage.Admitted }, DataScope.SchoolWide, new PageRequest(1, 20), CancellationToken);
        var ending = await queries.GetListAsync(
            filter with { MedicalCertificateEndsBy = _today.AddDays(30) }, DataScope.SchoolWide, new PageRequest(1, 20),
            CancellationToken);

        counts.Total.Should().Be(2);
        counts.ByStage.Should().BeEquivalentTo(new Dictionary<StudentStage, int>
        {
            [StudentStage.Learning] = 1,
            [StudentStage.Admitted] = 1
        });
        counts.MedicalCertificateEnding.Should().Be(1);
        var row = admittedOnly.Items.Should().ContainSingle().Which;
        row.Id.Should().Be(admittedContract.Id);
        row.Stage.Should().Be(StudentStage.Admitted);
        row.AdmittedOn.Should().Be(_today);
        row.MedicalCertificateValidUntil.Should().Be(_today.AddDays(10));
        row.StateExamReports.Should().Be(1);
        ending.Items.Select(item => item.Id).Should().Equal(admittedContract.Id);
    }
}
