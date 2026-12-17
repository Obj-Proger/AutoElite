namespace AutoElite.Application.Contracts.AssignContractCurator;

/// <summary>
/// Hands a student over to another manager: the manager becomes the curator of the contract, takes over the office
/// chat with its history, and both the manager and the student are told.
/// </summary>
/// <param name="ContractId">The contract; it takes the place of the one in the route.</param>
/// <param name="CuratorId">The manager who looks after the student from now on.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager)]
public sealed record AssignContractCuratorCommand(Guid ContractId, Guid CuratorId) : ICommand;
