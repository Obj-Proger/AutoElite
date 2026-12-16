using AutoElite.Application.SignatureAgreements.AcceptSignatureAgreement;
using AutoElite.Application.SignatureAgreements.GetDefaultSignatureAgreement;
using AutoElite.Application.SignatureAgreements.PublishSignatureAgreement;
using AutoElite.Application.Users;
using AutoElite.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace AutoElite.API.DemoData;

internal sealed partial class DemoDataSeeder
{
    // The demo users who have not accepted the agreement on the electronic signature yet, to show the screen that asks.
    private static readonly HashSet<string> _agreementPending = ["student3", "student8"];

    // The sign-in of the demo as a careful school has it: the administrator and the managers sign in with a code, and
    // the agreement on the electronic signature is published and accepted by almost everyone.
    private async Task SecureSignInAsync(DemoSchool school, CancellationToken cancellationToken)
    {
        var edition = await SendAsync(
            school.Administrator,
            new PublishSignatureAgreementCommand(
                await QueryAsync(school.Administrator, new GetDefaultSignatureAgreementQuery(), cancellationToken)),
            cancellationToken);

        var people = new List<(string Login, DemoCaller Caller)>
        {
            (DemoCatalog.Administrator.Login, school.Administrator),
            ("manager", school.Manager),
            ("manager2", school.NorthManager),
            ("theory", school.Theory),
            ("theory2", school.NorthTheory),
            ("driving", school.Driving),
            ("driving2", school.SecondDriving),
            ("driving3", school.NorthDriving)
        };
        people.AddRange(school.Students.Select(student => (student.Key, student.Value)));

        foreach (var (login, caller) in people.Where(person => !_agreementPending.Contains(person.Login)))
            await SendAsync(caller, new AcceptSignatureAgreementCommand(edition), cancellationToken);

        if (!IsAuthenticatorKey(options.Value.AuthenticatorKey))
        {
            if (!string.IsNullOrEmpty(options.Value.AuthenticatorKey))
                LogAuthenticatorKeyInvalid(logger);

            return;
        }

        foreach (var caller in new[] { school.Administrator, school.Manager, school.NorthManager })
            await ConnectAuthenticatorAsync(caller.UserId, options.Value.AuthenticatorKey!, cancellationToken);

        school.Facts.SignInWithCode = true;
    }

    // Connects the authenticator app of the configured key, as the user would by scanning it; the recovery codes are not
    // kept, since the administrator can reset the code of a demo user.
    private async Task ConnectAuthenticatorAsync(Guid userId, string key, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var userManager = services.GetRequiredService<UserManager<UserAccount>>();
        var account = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException($"The demo user {userId} has no account.");
        var keyStore = (IUserAuthenticatorKeyStore<UserAccount>)services.GetRequiredService<IUserStore<UserAccount>>();
        await keyStore.SetAuthenticatorKeyAsync(account, key.ToUpperInvariant(), cancellationToken);
        await userManager.UpdateAsync(account);
        await services.GetRequiredService<IIdentityService>().EnableTwoFactorAsync(userId, cancellationToken);
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
    }

    // A key an authenticator app takes: Base32 letters and digits, at least 80 bits.
    private static bool IsAuthenticatorKey(string? key) =>
        key is { Length: >= 16 } && key.All(character => char.IsAsciiLetter(character) || character is >= '2' and <= '7');

    [LoggerMessage(Level = LogLevel.Warning, Message = "DemoData:AuthenticatorKey is not a Base32 key of 16 or more characters, so demo users sign in without a code")]
    private static partial void LogAuthenticatorKeyInvalid(ILogger logger);
}
