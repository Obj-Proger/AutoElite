using AutoElite.Application.Contracts;

namespace AutoElite.Application.Chats.OpenOfficeChat;

/// <summary>
/// Finds the student's current curator, checks that the caller is the student or that curator, and returns the office
/// chat; a chat whose members fell behind a hand-over is brought up to date.
/// </summary>
internal sealed class OpenOfficeChatCommandHandler(
    IChatRepository chatRepository,
    IContractQueries contractQueries,
    ICurrentUser currentUser,
    TimeProvider timeProvider) : ICommandHandler<OpenOfficeChatCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(OpenOfficeChatCommand command, CancellationToken cancellationToken)
    {
        var callerId = currentUser.GetRequiredUserId();
        var studentId = command.StudentId ?? callerId;
        var curator = await contractQueries.GetStudentCuratorAsync(studentId, cancellationToken);
        if (studentId != callerId && curator?.Id != callerId)
            return Result.Failure<Guid>(ApplicationErrors.Contract.NotTheCurator);

        if (curator is null)
            return Result.Failure<Guid>(ApplicationErrors.Contract.NoCurator);

        var utcNow = timeProvider.GetUtcNow().UtcDateTime;
        var chat = await chatRepository.GetDirectAsync(Chat.BuildOfficeKey(studentId), cancellationToken);
        if (chat is not null)
        {
            if (!chat.IsCurrentMember(curator.Id))
                chat.HandOver(studentId, curator.Id, utcNow);

            return chat.Id;
        }

        var chatResult = Chat.CreateOffice(studentId, curator.Id, utcNow);
        if (chatResult.IsFailure)
            return Result.Failure<Guid>(chatResult.Error);

        chatRepository.Add(chatResult.Value);

        return chatResult.Value.Id;
    }
}
