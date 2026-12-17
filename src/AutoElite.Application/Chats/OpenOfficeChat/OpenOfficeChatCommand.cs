namespace AutoElite.Application.Chats.OpenOfficeChat;

/// <summary>
/// Opens the office chat of a student, where the student writes to the school and the curator answers, creating it on
/// first use. A student opens their own; a manager opens the chat of a student they curate.
/// </summary>
/// <param name="StudentId">The student; empty for the caller's own chat.</param>
[RequireRoles(UserRole.Student, UserRole.Manager)]
public sealed record OpenOfficeChatCommand(Guid? StudentId = null) : ICommand<Guid>;
