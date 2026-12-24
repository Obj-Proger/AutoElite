using AutoElite.Application.Vehicles;
using AutoElite.Domain.Entities;

namespace AutoElite.API.DemoData;

/// <summary>The papers, the services, the repairs and the journals of the vehicles.</summary>
internal sealed partial class DemoDataSeeder
{
    // The fleet as of today: the insurance of the Vesta ends soon and its oil is due, the inspection of the Rio has ended and
    // a repair of it is planned over booked lessons, and the Granta stands in a repair.
    private async Task KeepFleetAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        var (administrator, today) = (school.Administrator, school.Today);
        Task Send(DemoCaller caller, ICommand command) => SendAsync(caller, command, cancellationToken);
        Task Assign(Guid vehicle, DemoCaller instructor) => Send(administrator, new AssignVehicleInstructorCommand(vehicle, instructor.UserId));
        Task<Guid> Paper(Guid vehicle, BuiltInListItem kind, string? number, DateOnly? until) =>
            SendAsync(administrator, new AddVehiclePaperCommand(vehicle, kind.Id, number, until?.AddYears(-1), until, null), cancellationToken);
        Task Plan(Guid vehicle, BuiltInListItem work, int? everyKm, int? everyMonths, int daysAgo, int doneKm) =>
            Send(administrator, new PlanVehicleMaintenanceCommand(vehicle, work.Id, everyKm, everyMonths, today.AddDays(-daysAgo), doneKm));
        Task<Guid> Note(
            DemoCaller author, Guid vehicle, VehicleEventKind kind, BuiltInListItem? work, int daysAgo, int? km, decimal? cost, string comment) =>
            SendAsync(author, new RecordVehicleEventCommand(
                vehicle, new VehicleEventInput(kind, work?.Id, today.AddDays(-daysAgo), km, cost, comment)), cancellationToken);

        await Assign(school.Vesta, school.Driving);
        await Assign(school.Rio, school.SecondDriving);

        var insurance = await Paper(school.Vesta, BuiltInListItems.Insurance, "ХХХ 0301122334", today.AddDays(24));
        await AttachPdfAsync(
            administrator, EntityKind.VehiclePaper, insurance, "osago.pdf",
            new DemoDocument("Полис ОСАГО", ["Lada Vesta, А100АА799", $"Действует до {today.AddDays(24):dd.MM.yyyy}"]), null, cancellationToken);
        await Paper(school.Vesta, BuiltInListItems.Inspection, "145608012500311", today.AddDays(190));
        await Paper(school.Vesta, BuiltInListItems.Registration, "99 45 120011", null);
        await Paper(school.Rio, BuiltInListItems.Insurance, "ХХХ 0301122335", today.AddDays(150));
        await Paper(school.Rio, BuiltInListItems.Inspection, "145608012500312", today.AddDays(-5));
        await Paper(school.Rio, BuiltInListItems.ComprehensiveInsurance, "КС 7700118", today.AddDays(150));
        await Paper(school.Granta, BuiltInListItems.Insurance, "ХХХ 0301122336", today.AddDays(60));
        await Paper(school.Solaris, BuiltInListItems.Insurance, "ХХХ 0301122337", today.AddDays(210));
        await Paper(school.Solaris, BuiltInListItems.Inspection, "145608012500314", today.AddDays(210));

        await Plan(school.Vesta, BuiltInListItems.OilChange, 10_000, 12, 200, 32_900);
        await Plan(school.Vesta, BuiltInListItems.BrakePads, 30_000, null, 200, 32_900);
        await Plan(school.Vesta, BuiltInListItems.SeasonalTyres, null, 6, 50, 41_000);
        await Plan(school.Rio, BuiltInListItems.OilChange, 10_000, 12, 90, 39_500);
        await Plan(school.Rio, BuiltInListItems.TimingBelt, 90_000, 60, 700, 0);

        await Note(administrator, school.Vesta, VehicleEventKind.Maintenance, BuiltInListItems.OilChange, 200, 32_900, 5_400m,
            "Масло и масляный фильтр");
        await Note(school.Driving, school.Vesta, VehicleEventKind.Tyres, BuiltInListItems.SeasonalTyres, 50, 41_000, 3_200m,
            "Зимняя резина, балансировка");
        await Note(school.Driving, school.Vesta, VehicleEventKind.Repair, BuiltInListItems.OtherWork, 12, null, 1_150m,
            "Замена лампы ближнего света");
        await Note(school.SecondDriving, school.Rio, VehicleEventKind.Accident, null, 30, null, null,
            "Царапина на заднем бампере на парковке, без ГИБДД");

        await Send(administrator, new RecordVehicleOdometerCommand(school.Granta, 78_300));
        await SendAsync(administrator, new SendVehicleToRepairCommand(
            school.Granta, today.AddDays(-4), today.AddDays(9), "Замена сцепления"), cancellationToken);
        await SendAsync(administrator, new SendVehicleToRepairCommand(
            school.Rio, today.AddDays(4), today.AddDays(6), "Покраска бампера"), cancellationToken);
    }
}
