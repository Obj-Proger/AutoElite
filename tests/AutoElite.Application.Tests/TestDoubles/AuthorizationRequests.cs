using AutoElite.Application.Common.Authorization;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.TestDoubles;

[AllowAnonymousRequest]
internal sealed record PublicCommand : ICommand;

[RequireRoles(UserRole.Manager, UserRole.Administrator)]
internal sealed record ManagerCommand : ICommand;

[RequireRoles(UserRole.Administrator)]
internal sealed record AdministratorQuery : IQuery<int>;

[AllowAnonymousRequest]
[RequireRoles(UserRole.Manager)]
internal sealed record ContradictoryCommand : ICommand;

[SystemRequest]
internal sealed record SystemCommand : ICommand;

[SystemRequest]
[RequireRoles(UserRole.Administrator)]
internal sealed record SystemAndRolesCommand : ICommand;

[RequireRoles(UserRole.Manager, UserRole.Administrator)]
[RequirePermission(Permission.RefundPayments)]
internal sealed record RefundLikeCommand : ICommand;

[RequireRoles(UserRole.Student, UserRole.Manager)]
[RequirePermission(Permission.ManageDrivingBookings)]
internal sealed record BookingLikeCommand : ICommand;

[RequirePermission(Permission.RefundPayments)]
internal sealed record PermissionWithoutRolesCommand : ICommand;

[AllowBeforeTwoFactorSetup]
internal sealed record TwoFactorSetupLikeCommand : ICommand;
