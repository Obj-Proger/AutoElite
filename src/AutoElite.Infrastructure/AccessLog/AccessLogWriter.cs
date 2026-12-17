using AutoElite.Application.AccessLog;
using AutoElite.Application.Users.Sessions;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Authentication;
using AutoElite.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace AutoElite.Infrastructure.AccessLog;

/// <summary>
/// Writes the access log in a database context of its own, so that a record is saved at once and alone, whatever the
/// request left in its own context. The person whose data it was is found from the record the action names: a contract
/// leads to its student, a document to its owner. The device is the one of the session, as the list of sessions names it.
/// </summary>
internal sealed class AccessLogWriter(
    IServiceScopeFactory scopeFactory,
    ICurrentUser currentUser,
    IClientContext clientContext,
    TimeProvider timeProvider) : IAccessLog
{
    /// <inheritdoc />
    public async Task RecordAsync(
        PersonalDataAction action, Guid? recordId, string? details, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is not { } userId)
            return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AutoEliteDbContext>();

        var subject = await SubjectAsync(dbContext, action, recordId, cancellationToken);
        if (subject.UserId == userId)
            return;

        var deviceName = await SessionDeviceAsync(dbContext, cancellationToken)
            ?? DeviceNames.Describe(null, clientContext.UserAgent);

        dbContext.Set<AccessLogRecord>().Add(AccessLogRecord.Create(
            timeProvider.GetUtcNow().UtcDateTime, userId, action, recordId, subject, details, clientContext.Address, deviceName));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task<AccessLogSubject> SubjectAsync(
        AutoEliteDbContext dbContext, PersonalDataAction action, Guid? recordId, CancellationToken cancellationToken)
    {
        if (recordId is not { } id)
            return AccessLogSubject.None;

        return action switch
        {
            PersonalDataAction.ViewContract or PersonalDataAction.ChangeContractParties
                => AccessLogSubject.User(await StudentOfContractAsync(dbContext, id, cancellationToken)),
            PersonalDataAction.OpenDocument => await OwnerOfDocumentAsync(dbContext, id, cancellationToken),
            PersonalDataAction.ViewLead or PersonalDataAction.ChangeLead => AccessLogSubject.Lead(id),
            PersonalDataAction.ExportReport => AccessLogSubject.None,
            _ => AccessLogSubject.User(id)
        };
    }

    private static Task<Guid?> StudentOfContractAsync(AutoEliteDbContext dbContext, Guid contractId, CancellationToken cancellationToken) =>
        dbContext.Set<Contract>().AsNoTracking()
            .Where(contract => contract.Id == contractId)
            .Select(contract => (Guid?)contract.StudentId)
            .FirstOrDefaultAsync(cancellationToken);

    private static async Task<AccessLogSubject> OwnerOfDocumentAsync(
        AutoEliteDbContext dbContext, Guid documentId, CancellationToken cancellationToken)
    {
        var owner = await dbContext.Set<Document>().AsNoTracking()
            .Where(document => document.Id == documentId)
            .Select(document => new { document.Owner.Kind, document.Owner.Id })
            .FirstOrDefaultAsync(cancellationToken);

        return owner?.Kind switch
        {
            EntityKind.User => AccessLogSubject.User(owner.Id),
            EntityKind.Lead => AccessLogSubject.Lead(owner.Id),
            EntityKind.Contract => AccessLogSubject.User(await StudentOfContractAsync(dbContext, owner.Id, cancellationToken)),
            _ => AccessLogSubject.None
        };
    }

    private async Task<string?> SessionDeviceAsync(AutoEliteDbContext dbContext, CancellationToken cancellationToken)
    {
        if (currentUser.SessionId is not { } sessionId)
            return null;

        return await dbContext.Set<RefreshToken>().AsNoTracking()
            .Where(token => token.SessionId == sessionId)
            .OrderByDescending(token => token.CreatedAtUtc)
            .Select(token => token.DeviceName)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
