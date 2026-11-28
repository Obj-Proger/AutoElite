using AutoElite.Application.Common.Abstractions;

namespace AutoElite.Application.Tests.TestDoubles;

internal sealed class FakePushSender : IPushSender
{
    public List<(IReadOnlyList<string> InstallationIds, PushMessage Message)> Sent { get; } = [];

    public HashSet<string> UnknownInstallations { get; } = [];

    public Exception? Failure { get; set; }

    public Task<IReadOnlyList<string>> SendAsync(
        IReadOnlyList<string> installationIds, PushMessage message, CancellationToken cancellationToken = default)
    {
        if (Failure is not null)
            throw Failure;

        Sent.Add((installationIds, message));

        return Task.FromResult<IReadOnlyList<string>>([.. installationIds.Where(UnknownInstallations.Contains)]);
    }
}
