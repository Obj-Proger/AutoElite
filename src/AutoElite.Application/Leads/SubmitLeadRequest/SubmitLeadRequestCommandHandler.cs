using AutoElite.Application.Lists;
using AutoElite.Application.PrivacyPolicies;

namespace AutoElite.Application.Leads.SubmitLeadRequest;

/// <summary>
/// Creates a website lead with the consent of the person after checking the consent and the chosen branch. Its source is
/// the built-in website item, which cannot be hidden. The advertisement the person came by is kept, and the queue gives
/// the lead out when the school distributes leads in turn.
/// </summary>
internal sealed class SubmitLeadRequestCommandHandler(
    IRepository<Lead> leadRepository,
    IRepository<Branch> branchRepository,
    IListItemRepository listItemRepository,
    IPrivacyPolicyRepository policyRepository,
    LeadQueue leadQueue,
    TimeProvider timeProvider) : ICommandHandler<SubmitLeadRequestCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SubmitLeadRequestCommand command, CancellationToken cancellationToken)
    {
        var utcNow = timeProvider.GetUtcNow().UtcDateTime;

        var consentResult = await PrivacyConsents.RequireAsync(policyRepository, command.ConsentedPolicyVersion, utcNow, cancellationToken);
        if (consentResult.IsFailure)
            return consentResult;

        var branchResult = await BranchChecks.CheckAsync(branchRepository, command.BranchId, DataScope.SchoolWide, cancellationToken);
        if (branchResult.IsFailure)
            return branchResult;

        var contactResult = LeadContact.Parse(command.Phone, command.Email);
        if (contactResult.IsFailure)
            return Result.Failure(contactResult.Error);

        var website = await listItemRepository.GetByIdAsync(BuiltInListItems.Website.Id, cancellationToken)
            ?? throw new InvalidOperationException("The built-in website source is missing; the database migrations create it.");

        var leadResult = Lead.Create(
            command.ContactName,
            contactResult.Value.Phone,
            contactResult.Value.Email,
            website,
            command.DesiredCategory,
            command.Comment,
            command.BranchId,
            null,
            utcNow);
        if (leadResult.IsFailure)
            return Result.Failure(leadResult.Error);

        var lead = leadResult.Value;
        lead.RecordConsent(consentResult.Value);
        lead.RecordAttribution(LeadAttribution.Create(command.UtmSource, command.UtmMedium, command.UtmCampaign, command.LandingPage));
        await leadQueue.AssignAsync(lead, cancellationToken);
        leadRepository.Add(lead);

        return Result.Success();
    }
}
