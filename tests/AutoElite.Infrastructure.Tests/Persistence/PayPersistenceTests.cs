using AutoElite.Domain.Enums;
using AutoElite.Domain.Policies;
using AutoElite.Infrastructure.Persistence.Queries;
using AutoElite.Infrastructure.Persistence.Repositories;

namespace AutoElite.Infrastructure.Tests.Persistence;

public sealed class PayPersistenceTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    private static readonly DateTime _day = new(2026, 4, 14, 0, 0, 0, DateTimeKind.Utc);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    private static DateTime Now => FixedClock.Default.UtcNow;

    private async Task SaveAsync(params object[] records)
    {
        await using var context = database.CreateContext();
        context.AddRange(records);
        await new UnitOfWork(context).SaveChangesAsync(CancellationToken);
    }

    [Fact]
    public async Task Work_CountsLessonsHeldAndHoursBurnt_AndTellsWhatIsNotMarked()
    {
        var instructor = TrainingRecords.Person("Кузнецов");
        var student = TrainingRecords.Person("Волков");
        var course = TrainingRecords.NewCourse();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var vehicle = Vehicle.Register(
                LicensePlate.Create("РА" + string.Concat(Guid.NewGuid().ToString("N").Where(char.IsDigit).Take(8))).Value,
                "Lada", "Vesta", 2024, LicenseCategory.B, Transmission.Manual, null, Now)
            .Value;

        DrivingSlot Booked(int hour)
        {
            var slot = DrivingSlot.Offer(
                    instructor.Id, vehicle, LessonPlace.Unknown,
                    TimeInterval.Create(_day.AddHours(hour), _day.AddHours(hour + 2)).Value, Now)
                .Value;
            slot.Book(contract, Now).IsSuccess.Should().BeTrue();

            return slot;
        }

        var held = Booked(6);
        held.Complete(contract, new LessonOutcome(1.5m, []), 10, _day.AddHours(8)).IsSuccess.Should().BeTrue();
        var burnt = Booked(9);
        burnt.MarkNoShow(contract, null, null, new MissedLessonTerms(MissedLessonConsequence.BurnHours, TimeSpan.FromHours(24)), _day.AddHours(11)).IsSuccess.Should().BeTrue();
        var notMarked = Booked(12);
        await SaveAsync(instructor, student, course, contract, vehicle, held, burnt, notMarked);
        await using var context = database.CreateContext();
        var queries = new PayQueries(context);

        var work = await queries.GetWorkAsync(_day, _day.AddDays(1), instructor.Id, CancellationToken);
        var unmarked = await queries.CountUnmarkedAsync(_day, _day.AddDays(1), CancellationToken);

        work.Select(row => (row.Kind, row.Hours)).Should().Equal((PayLineKind.Driving, 1.5m), (PayLineKind.Burnt, 2m));
        work[0].Subject.Should().Be("Волков Иван Петрович");
        unmarked[instructor.Id].Should().Be(1);
    }

    [Fact]
    public async Task Work_CountsExamsWithResults_AndTellsOfThoseWithout()
    {
        var examiner = TrainingRecords.Person("Никитин");
        var student = TrainingRecords.Person("Ершов");
        var course = TrainingRecords.NewCourse();
        var contract = TrainingRecords.NewContract(TrainingRecords.Number(), student, course);
        var group = TrainingRecords.NewGroup(course, examiner);
        group.Enroll(contract, Now).IsSuccess.Should().BeTrue();

        Exam Planned(int hour)
        {
            var exam = Exam.Schedule(group, ExamKind.Practice, null, _day.AddHours(hour), Now, 90).Value;
            exam.AssignExaminer(examiner.Id, 90, examiner.Id, Now).IsSuccess.Should().BeTrue();

            return exam;
        }

        var held = Planned(6);
        held.RecordPracticeResult(group, contract, true, 90, null, examiner.Id, _day.AddHours(7)).IsSuccess.Should().BeTrue();
        var notMarked = Planned(10);
        var cancelled = Planned(14);
        cancelled.Cancel("Снег", Now).IsSuccess.Should().BeTrue();
        await SaveAsync(examiner, student, course, contract, group, held, notMarked, cancelled);
        await using var context = database.CreateContext();
        var queries = new PayQueries(context);

        var work = await queries.GetWorkAsync(_day, _day.AddDays(1), examiner.Id, CancellationToken);
        var unmarked = await queries.CountUnmarkedAsync(_day, _day.AddDays(1), CancellationToken);

        var row = work.Should().ContainSingle().Which;
        (row.Kind, row.Hours, row.Subject).Should().Be((PayLineKind.Exam, 1.5m, group.Name));
        unmarked[examiner.Id].Should().Be(1);
    }

    [Fact]
    public async Task Pay_KeepsRatesAdjustmentsAndClosedMonths()
    {
        var person = TrainingRecords.Person("Морозов");
        await SaveAsync(person);
        var month = new DateOnly(2026, 2, 1);
        var rate = PayRate.Set(person.Id, month, new PayTerms(700, null, 50, 30_000, 450)).Value;
        var adjustment = PayAdjustment.Enter(person.Id, month, -500, "Штраф", person.Id).Value;
        PayLine[] lines =
        [
            new(PayLineKind.Driving, 62, 700, 43_400, null, null),
            new(PayLineKind.Correction, null, null, -700, month.AddMonths(-1), null),
            new(PayLineKind.Adjustment, null, null, -500, null, "Штраф")
        ];
        var period = PayPeriod.Close(
            month, month.AddMonths(1), new Dictionary<Guid, IReadOnlyList<PayLine>> { [person.Id] = lines },
            Currency.Create("RUB").Value, person.Id, Now).Value;
        await SaveAsync(rate, adjustment, period);

        await using (var context = database.CreateContext())
        {
            var queries = new PayQueries(context);
            (await queries.GetRatesAsync(person.Id, CancellationToken)).Should().ContainSingle()
                .Which.Terms.Should().Be(new PayTerms(700, null, 50, 30_000, 450));
            (await queries.GetAdjustmentsAsync(month, CancellationToken))
                .Should().ContainSingle(item => item.UserId == person.Id).Which.Amount.Should().Be(-500);
            var stored = (await queries.GetPeriodsAsync(CancellationToken)).Should().ContainSingle(item => item.Month == month).Which;
            stored.Statements.Should().ContainSingle().Which.Lines.Should().Equal(lines);
            (await new PayPeriodRepository(context).GetLastMonthAsync(CancellationToken)).Should().Be(month);
        }

        var again = () => SaveAsync(PayRate.Set(person.Id, month, new PayTerms(800, null, 50, null)).Value);

        await again.Should().ThrowAsync<ConcurrencyConflictException>();
    }
}
