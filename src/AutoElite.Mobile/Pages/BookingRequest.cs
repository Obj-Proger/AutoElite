namespace AutoElite.Mobile.Pages;

/// <summary>The slot chosen on the schedule, or none, with which the page of booking opens.</summary>
/// <param name="ContractId">The contract the lesson is taken under.</param>
/// <param name="SlotId">The slot, or <see langword="null"/> to choose one.</param>
public sealed record BookingRequest(Guid ContractId, Guid? SlotId);
