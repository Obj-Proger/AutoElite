using AutoElite.Application.Pay;
using AutoElite.Application.Staff;
using AutoElite.Domain.Entities;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.API.DemoData;

/// <summary>The documents and the absences of the staff.</summary>
internal sealed partial class DemoDataSeeder
{
    // The staff as of today: a medical certificate ends in a week, a manager is on sick leave with a stand-in, one instructor
    // has an approved vacation over booked lessons and another waits for the answer to a request.
    private async Task KeepStaffAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        var (administrator, today) = (school.Administrator, school.Today);
        Task<Guid> Paper(DemoCaller person, BuiltInListItem kind, string? number, DateOnly? from, DateOnly? until) =>
            SendAsync(administrator, new AddStaffPaperCommand(person.UserId, kind.Id, number, from, until, null), cancellationToken);
        Task<AbsenceOutcome> Away(
            DemoCaller caller, DemoCaller person, AbsenceKind kind, int from, int until, string? comment, DemoCaller? standIn = null) =>
            SendAsync(caller, new EnterAbsenceCommand(
                kind, today.AddDays(from), today.AddDays(until), comment, standIn?.UserId, person.UserId), cancellationToken);

        var licence = await Paper(
            school.Driving, BuiltInListItems.DrivingLicence, "99 20 415566", today.AddYears(-4), today.AddYears(6));
        await AttachPdfAsync(
            administrator, EntityKind.StaffPaper, licence, "licence.pdf",
            new DemoDocument("Водительское удостоверение", ["99 20 415566", $"Действует до {today.AddYears(6):dd.MM.yyyy}"]), null,
            cancellationToken);
        await Paper(school.Driving, BuiltInListItems.StaffMedicalCertificate, "66 01871", today.AddDays(-358), today.AddDays(7));
        await Paper(school.Driving, BuiltInListItems.InstructorCertificate, "ИН-2214", today.AddYears(-2), today.AddYears(3));
        await Paper(school.SecondDriving, BuiltInListItems.DrivingLicence, "99 17 208831", today.AddYears(-9), today.AddDays(28));
        await Paper(school.SecondDriving, BuiltInListItems.StaffMedicalCertificate, "66 01904", today.AddDays(-100), today.AddDays(265));
        await Paper(school.NorthDriving, BuiltInListItems.DrivingLicence, "99 22 730145", today.AddYears(-2), today.AddYears(8));
        await Paper(school.Theory, BuiltInListItems.InstructorCertificate, "ПТ-0318", today.AddYears(-1), today.AddYears(4));

        await Away(administrator, school.NorthManager, AbsenceKind.SickLeave, -1, 3, null, school.Manager);
        await Away(administrator, school.SecondDriving, AbsenceKind.Vacation, 8, 14, "Ежегодный отпуск", school.Driving);
        await Away(school.NorthDriving, school.NorthDriving, AbsenceKind.Vacation, 20, 26, "Поездка к родителям");
    }

    // Everyone who teaches has rates from the day the school opened, the month before is closed, and this one has an addition.
    private async Task KeepPayAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        var (administrator, today) = (school.Administrator, school.Today);
        DateOnly month = new(today.Year, today.Month, 1);
        Task Send(ICommand command) => SendAsync(administrator, command, cancellationToken);
        Task Rate(DemoCaller person, decimal? drivingHour, decimal? theoryHour, decimal? salary) =>
            Send(new SetPayRateCommand(
                person.UserId, month.AddMonths(-6), new PayTerms(drivingHour, theoryHour, PayTerms.DefaultBurntPercent, salary, drivingHour ?? theoryHour)));

        await Rate(school.Driving, 700m, null, null);
        await Rate(school.SecondDriving, 700m, null, null);
        await Rate(school.NorthDriving, 650m, null, null);
        await Rate(school.Theory, null, 650m, null);
        await Rate(school.NorthTheory, null, 600m, null);
        await Rate(school.Manager, null, null, 45_000m);
        await Rate(school.NorthManager, null, null, 42_000m);

        await Send(new ClosePayMonthCommand(month.AddMonths(-1), WithUnmarked: true));
        await SendAsync(
            administrator, new AddPayAdjustmentCommand(school.Driving.UserId, month, 1_050m, "Замена в субботу"), cancellationToken);
    }
}
