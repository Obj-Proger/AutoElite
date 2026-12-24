using System.Diagnostics.CodeAnalysis;
using AutoElite.API.Authentication;
using AutoElite.Application.Common;
using AutoElite.Application.Documents.AttachDocument;
using AutoElite.Application.PrivacyPolicies;
using AutoElite.Application.Users;
using AutoElite.Application.Users.AcceptInvitation;
using AutoElite.Application.Users.SetMyPhoto;
using AutoElite.Domain.Entities;
using AutoElite.Domain.ValueObjects;
using Microsoft.Extensions.Options;

namespace AutoElite.API.DemoData;

/// <summary>
/// Creates the demo data when the host starts, once, in a school that does not have it yet: a driving school in Moscow
/// with two branches, a group three weeks into its training and students at every stage, from a new contract to a
/// graduate (see <see cref="DemoCatalog"/>). Each step is a command of the application, sent on behalf of the demo user
/// who would take it, such as the theory instructor who schedules their lessons, so that the data passes the same
/// rules and has the same side effects as data entered by hand; the past, such as the lessons already held, is created
/// with the <see cref="DemoClock"/> turned back to when it happened (see <see cref="DemoTimeline"/>). Only the users
/// are registered directly, as an invitation would, with the password of the options. Then the demo kit is written
/// (see <see cref="DemoKit"/>). A failure is logged and the host starts anyway; a new database starts again.
/// </summary>
internal sealed partial class DemoDataSeeder(
    IServiceScopeFactory scopeFactory,
    IOptions<DemoDataOptions> options,
    DemoClock clock,
    IHostEnvironment environment,
    ILogger<DemoDataSeeder> logger) : IHostedService
{
    /// <summary>The domain of the addresses of the demo users, reserved for examples, so that no email reaches anybody.</summary>
    public const string EmailDomain = "autoelite.example";

    private const int MaxAttempts = 5;

    /// <inheritdoc />
    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "The demo data is optional: whatever stops it, such as a lost database, is logged and the host starts anyway.")]
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (options.Value.Password is not { Length: > 0 } password)
        {
            LogNoPassword(logger);

            return;
        }

        DemoFacts facts;
        try
        {
            if (await HasDemoDataAsync(cancellationToken))
                return;

            LogCreating(logger);
            facts = await CreateAsync(password, cancellationToken);
            LogCreated(logger, EmailDomain);
        }
        catch (InvalidOperationException exception)
        {
            // A step the rules refused; its message names the command and the error.
            LogFailed(logger, exception.Message);

            return;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailedUnexpectedly(logger, exception);

            return;
        }
        finally
        {
            clock.Reset();
        }

        var folder = DemoKit.FolderOf(options.Value, environment);
        try
        {
            DemoKit.Write(folder, facts);
            LogKitWritten(logger, folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogKitFailed(logger, folder, exception.Message);
        }
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    // The version of the privacy policy the people of the demo agree to once the administrator has published it.
    private int? _policyVersion;

    private static Email EmailOf(string login) => Email.Create($"{login}@{EmailDomain}").Value;

    private async Task<bool> HasDemoDataAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();

        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        return await users.EmailExistsAsync(EmailOf(DemoCatalog.Administrator.Login), cancellationToken);
    }

    // Registers a person of the catalog with their role and a sign-in account, as an invitation does, and accepts the
    // invitation with the password, as the person would.
    private async Task<DemoCaller> RegisterAsync(DemoPerson person, Guid? branchId, string password, CancellationToken cancellationToken)
    {
        var user = User.Create(
                FullName.Create(person.LastName, person.FirstName, person.MiddleName).Value,
                EmailOf(person.Login),
                person.Phone is null ? null : PhoneNumber.Create(person.Phone).Value,
                branchId,
                clock.GetUtcNow().UtcDateTime,
                person.Language)
            .Value;

        string token;
        await using (var scope = scopeFactory.CreateAsyncScope())
        {
            var services = scope.ServiceProvider;
            services.GetRequiredService<IUserRepository>().Add(user);
            services.GetRequiredService<IUserRoleRepository>().Add(UserRoleAssignment.Create(user.Id, person.Role).Value);
            var identity = services.GetRequiredService<IIdentityService>();
            await identity.CreateAccountAsync(user.Id, user.Email, cancellationToken);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
            token = await identity.GenerateInvitationTokenAsync(user.Id, cancellationToken);

            // The administrator registers before the demo school publishes its policy; a database where a policy is
            // already published asks them to agree to that one.
            _policyVersion ??= (await services.GetRequiredService<IPrivacyPolicyRepository>().GetCurrentAsync(cancellationToken))
                ?.Version;
        }

        await SendAsync(null, new AcceptInvitationCommand(user.Id, token, password, _policyVersion), cancellationToken);

        return new DemoCaller(user.Id, branchId, person.Role);
    }

    // Sets the avatar of a person, as they would from a photo: a square picture, which the applications show in a circle.
    private async Task SetAvatarAsync(DemoCaller caller, AvatarScene scene, int seed, CancellationToken cancellationToken)
    {
        var bytes = DemoAvatars.Jpeg(scene, seed);
        var documentId = await AttachAsync(
            caller, EntityKind.User, caller.UserId, "photo.jpg", "image/jpeg", bytes, null, cancellationToken);
        await SendAsync(caller, new SetMyPhotoCommand(documentId), cancellationToken);
    }

    // Attaches a file to a record on behalf of a user.
    private async Task<Guid> AttachAsync(
        DemoCaller caller,
        EntityKind kind,
        Guid ownerId,
        string fileName,
        string contentType,
        byte[] bytes,
        string? description,
        CancellationToken cancellationToken)
    {
        await using var content = new MemoryStream(bytes);

        return await SendAsync(
            caller, new AttachDocumentCommand(kind, ownerId, fileName, contentType, bytes.Length, description, content), cancellationToken);
    }

    // Attaches a demo document as a scanned PDF page.
    private Task<Guid> AttachPdfAsync(
        DemoCaller caller,
        EntityKind kind,
        Guid ownerId,
        string fileName,
        DemoDocument document,
        string? description,
        CancellationToken cancellationToken) =>
        AttachAsync(caller, kind, ownerId, fileName, "application/pdf", DemoDocuments.Pdf(document), description, cancellationToken);

    private async Task<TValue> SendAsync<TValue>(DemoCaller? caller, ICommand<TValue> command, CancellationToken cancellationToken) =>
        (await SendAsync<Result<TValue>>(caller, command, cancellationToken)).Value;

    private async Task<TValue> QueryAsync<TValue>(DemoCaller caller, IQuery<TValue> query, CancellationToken cancellationToken) =>
        (await SendAsync<Result<TValue>>(caller, query, cancellationToken)).Value;

    // Sends a command on behalf of a demo user, or of nobody, in a scope of its own, as a request of the API would be. The background
    // work of the host may change the same record at that moment, such as the stage of a contract; then the step is taken again.
    private async Task<TResult> SendAsync<TResult>(DemoCaller? caller, IRequest<TResult> command, CancellationToken cancellationToken)
        where TResult : Result
    {
        for (var attempt = 1; ; attempt++)
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            if (caller is not null)
                scope.ServiceProvider.GetRequiredService<ScopeCaller>().ActAs(caller);

            // An earlier attempt has read the file to its end.
            if (command is AttachDocumentCommand { Content: { } content })
                content.Position = 0;

            var result = await scope.ServiceProvider.GetRequiredService<IDispatcher>().Send(command, cancellationToken);
            if (result.IsSuccess)
                return result;

            if (result.Error != ApplicationErrors.Concurrency.Conflict || attempt == MaxAttempts)
                throw new InvalidOperationException($"{command.GetType().Name} failed: {result.Error.Code} {result.Error.Message}");
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "DemoData:Password is not set, so no demo data was created")]
    private static partial void LogNoPassword(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Creating the demo data, which takes a while; the API answers once it is created")]
    private static partial void LogCreating(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created the demo data; its users sign in at @{EmailDomain}")]
    private static partial void LogCreated(ILogger logger, string emailDomain);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "The demo data could not be created: {Reason}. Start with a new database to try again")]
    private static partial void LogFailed(ILogger logger, string reason);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "The demo data could not be created because of an unexpected error. Start with a new database to try again")]
    private static partial void LogFailedUnexpectedly(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Wrote the demo kit, its cheat sheet and the files to try, to {Folder}")]
    private static partial void LogKitWritten(ILogger logger, string folder);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The demo kit could not be written to {Folder}: {Reason}")]
    private static partial void LogKitFailed(ILogger logger, string folder, string reason);
}
