namespace AutoElite.Application.Vehicles;

/// <summary>The latest paper of a kind.</summary>
/// <param name="Id">The identifier of the paper.</param>
/// <param name="KindId">The kind, an item of the school's list.</param>
/// <param name="KindName">The name of the kind in the reader's language.</param>
/// <param name="Number">The number, if given.</param>
/// <param name="ValidFrom">The first day, if given.</param>
/// <param name="ValidUntil">The last day, or <see langword="null"/> if the paper has no term.</param>
/// <param name="Note">A note, if given.</param>
/// <param name="State">How close the end of the term is.</param>
/// <param name="IsCurrent">Whether it is the latest of its kind; the earlier ones are history.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record VehiclePaperItem(
    Guid Id,
    Guid KindId,
    string KindName,
    string? Number,
    DateOnly? ValidFrom,
    DateOnly? ValidUntil,
    string? Note,
    DueState State,
    bool IsCurrent,
    int FileCount);

/// <summary>A planned service of a vehicle.</summary>
/// <param name="WorkId">The kind of work, an item of the school's list.</param>
/// <param name="WorkName">The name of the work in the reader's language.</param>
/// <param name="EveryKm">How many kilometres pass between two services, if the distance counts.</param>
/// <param name="EveryMonths">How many months pass between two services, if the time counts.</param>
/// <param name="LastDoneOn">The day of the last service.</param>
/// <param name="LastDoneKm">The mileage at the last service.</param>
/// <param name="NextOn">The day of the next service, if the time counts.</param>
/// <param name="NextKm">The mileage of the next service, if the distance counts.</param>
/// <param name="State">How close the next service is.</param>
public sealed record MaintenanceItem(
    Guid WorkId,
    string WorkName,
    int? EveryKm,
    int? EveryMonths,
    DateOnly LastDoneOn,
    int LastDoneKm,
    DateOnly? NextOn,
    int? NextKm,
    DueState State);

/// <summary>A vehicle in the list of the fleet with what needs attention.</summary>
/// <param name="Vehicle">The vehicle.</param>
/// <param name="InstructorId">The instructor who looks after it, or <see langword="null"/> if it is shared.</param>
/// <param name="InstructorName">The full name of the instructor, if any.</param>
/// <param name="OdometerKm">The mileage last recorded, if any.</param>
/// <param name="OdometerAtUtc">When it was recorded.</param>
/// <param name="RepairFrom">The first day of the repair it is in or goes to, if any.</param>
/// <param name="RepairUntil">The day it is expected back.</param>
/// <param name="RepairReason">Why it is repaired, if given.</param>
/// <param name="IsInRepair">Whether it is in repair today.</param>
/// <param name="Papers">The current papers, the most urgent first.</param>
/// <param name="Maintenance">The planned services, the most urgent first.</param>
/// <param name="LessonsToMove">How many booked lessons fall on days the vehicle cannot be used.</param>
public sealed record FleetVehicleItem(
    VehicleItem Vehicle,
    Guid? InstructorId,
    string? InstructorName,
    int? OdometerKm,
    DateTime? OdometerAtUtc,
    DateOnly? RepairFrom,
    DateOnly? RepairUntil,
    string? RepairReason,
    bool IsInRepair,
    IReadOnlyList<VehiclePaperItem> Papers,
    IReadOnlyList<MaintenanceItem> Maintenance,
    int LessonsToMove);

/// <summary>An entry of the journal of a vehicle.</summary>
/// <param name="Id">The identifier of the entry.</param>
/// <param name="Kind">What happened.</param>
/// <param name="WorkId">The kind of work, if chosen.</param>
/// <param name="WorkName">The name of the work in the reader's language, if chosen.</param>
/// <param name="HappenedOn">The day it happened.</param>
/// <param name="OdometerKm">The mileage then, if written down.</param>
/// <param name="CostAmount">What it cost, if known.</param>
/// <param name="CostCurrency">The currency of the cost.</param>
/// <param name="Comment">The details, if given.</param>
/// <param name="RecordedByUserId">Who wrote the entry.</param>
/// <param name="RecordedByName">The full name of that user.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record VehicleEventItem(
    Guid Id,
    VehicleEventKind Kind,
    Guid? WorkId,
    string? WorkName,
    DateOnly HappenedOn,
    int? OdometerKm,
    decimal? CostAmount,
    string? CostCurrency,
    string? Comment,
    Guid RecordedByUserId,
    string RecordedByName,
    int FileCount);

/// <summary>Everything the page of a vehicle shows.</summary>
/// <param name="Vehicle">The vehicle with its current papers and planned services.</param>
/// <param name="PastPapers">The papers replaced by later ones, the latest first.</param>
/// <param name="Journal">The journal, the latest first.</param>
/// <param name="MayManage">Whether the caller manages the vehicle: its papers, repairs and services.</param>
/// <param name="MayWriteJournal">Whether the caller may add entries to the journal and record the mileage.</param>
public sealed record VehicleCard(
    FleetVehicleItem Vehicle,
    IReadOnlyList<VehiclePaperItem> PastPapers,
    IReadOnlyList<VehicleEventItem> Journal,
    bool MayManage,
    bool MayWriteJournal);

/// <summary>What the database keeps about a vehicle, before the terms are worked out for today.</summary>
/// <param name="Vehicle">The vehicle as the list shows it.</param>
/// <param name="Aggregate">The vehicle with its planned services.</param>
/// <param name="InstructorName">The full name of the instructor who looks after it, if any.</param>
/// <param name="Papers">Every paper with how many files it has.</param>
/// <param name="BookedStartsUtc">When the lessons booked on it from now on start, in UTC.</param>
public sealed record FleetRow(
    VehicleItem Vehicle,
    Vehicle Aggregate,
    string? InstructorName,
    IReadOnlyList<PaperRow> Papers,
    IReadOnlyList<DateTime> BookedStartsUtc);

/// <summary>A paper with how many files it has.</summary>
/// <param name="Paper">The paper.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record PaperRow(VehiclePaper Paper, int FileCount);

/// <summary>An entry of the journal with who wrote it and how many files it has.</summary>
/// <param name="Entry">The entry.</param>
/// <param name="RecordedByName">The full name of the writer.</param>
/// <param name="FileCount">How many files are attached.</param>
public sealed record VehicleEventRow(VehicleEvent Entry, string RecordedByName, int FileCount);

/// <summary>A booked lesson that cannot take place as planned, because its vehicle cannot be used that day.</summary>
/// <param name="Lesson">The lesson with its booking.</param>
/// <param name="Reason">Why the vehicle cannot be used.</param>
/// <param name="VehicleBackOn">The day the vehicle is expected back, if it is in repair.</param>
public sealed record LessonToMoveItem(DrivingSlots.DrivingScheduleItem Lesson, VehicleObstacle Reason, DateOnly? VehicleBackOn);
