namespace AutoElite.Application.Pricing.SaveScheduleTemplate;

/// <summary>
/// Adds a payment schedule template or changes one; contracts keep the schedule they got from it. A built-in template
/// given no name returns to its translated name.
/// </summary>
/// <param name="TemplateId">The template to change; empty to add one.</param>
/// <param name="Name">The name; required for a template the school adds.</param>
/// <param name="Kind">How the template spreads the price.</param>
/// <param name="Parts">The parts of a template of parts; ignored for a monthly template.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SaveScheduleTemplateCommand(
    Guid? TemplateId, string? Name, ScheduleTemplateKind Kind, IReadOnlyList<SchedulePartInput>? Parts) : ICommand<Guid>;

/// <summary>Creates or updates the template; a new one goes to the end of the catalog.</summary>
internal sealed class SaveScheduleTemplateCommandHandler(IScheduleTemplateRepository repository)
    : ICommandHandler<SaveScheduleTemplateCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(SaveScheduleTemplateCommand command, CancellationToken cancellationToken)
    {
        var parts = new List<SchedulePart>();
        foreach (var input in command.Kind == ScheduleTemplateKind.Parts ? command.Parts ?? [] : [])
        {
            var partResult = SchedulePart.Create(input.SharePercent, input.OffsetMonths, input.OffsetDays);
            if (partResult.IsFailure)
                return Result.Failure<Guid>(partResult.Error);

            parts.Add(partResult.Value);
        }

        if (command.TemplateId is not { } templateId)
        {
            var templates = await repository.GetAllAsync(cancellationToken);
            var sortOrder = templates.Count == 0 ? 1 : templates.Max(template => template.SortOrder) + 1;
            var created = PaymentScheduleTemplate.Create(command.Name, command.Kind, parts, sortOrder);
            if (created.IsFailure)
                return Result.Failure<Guid>(created.Error);

            repository.Add(created.Value);

            return created.Value.Id;
        }

        var existing = await repository.GetByIdAsync(templateId, cancellationToken);
        if (existing is null)
            return Result.Failure<Guid>(ApplicationErrors.NotFound<PaymentScheduleTemplate>());

        var renamed = existing.Rename(command.Name);
        if (renamed.IsFailure)
            return Result.Failure<Guid>(renamed.Error);

        var reshaped = existing.Reshape(command.Kind, parts);

        return reshaped.IsFailure ? Result.Failure<Guid>(reshaped.Error) : existing.Id;
    }
}
