using AutoElite.Application.Settings;

namespace AutoElite.Application.Leads.AssignWaitingLeads;

/// <summary>Loads a batch of the waiting leads and lets the queue give each one out.</summary>
internal sealed class AssignWaitingLeadsCommandHandler(
    SchoolSettingsProvider settingsProvider,
    ILeadRepository leadRepository,
    LeadQueue leadQueue) : ICommandHandler<AssignWaitingLeadsCommand>
{
    /// <summary>The most leads given out in one run; the next run continues.</summary>
    private const int BatchSize = 100;

    /// <inheritdoc />
    public async Task<Result> Handle(AssignWaitingLeadsCommand command, CancellationToken cancellationToken)
    {
        if ((await settingsProvider.GetAsync(cancellationToken)).LeadDistribution != LeadDistribution.RoundRobin)
            return Result.Success();

        foreach (var lead in await leadRepository.GetWaitingForManagerAsync(BatchSize, cancellationToken))
            await leadQueue.AssignAsync(lead, cancellationToken);

        return Result.Success();
    }
}
