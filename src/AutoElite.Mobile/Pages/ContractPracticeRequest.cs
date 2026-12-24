namespace AutoElite.Mobile.Pages;

/// <summary>A contract whose driving practice a page changes: its own instructor or its place on the waiting list.</summary>
/// <param name="ContractId">The contract.</param>
public sealed record ContractPracticeRequest(Guid ContractId);
