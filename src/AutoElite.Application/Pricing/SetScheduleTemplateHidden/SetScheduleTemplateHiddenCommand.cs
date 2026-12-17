using AutoElite.Application.Settings;

namespace AutoElite.Application.Pricing.SetScheduleTemplateHidden;

/// <summary>
/// Stops offering a payment schedule template, or offers it again. The template new contracts start with cannot be
/// hidden; choose another one first.
/// </summary>
/// <param name="TemplateId">The template.</param>
/// <param name="IsHidden">Whether to stop offering it.</param>
[RequireRoles(UserRole.Administrator)]
public sealed record SetScheduleTemplateHiddenCommand(Guid TemplateId, bool IsHidden) : ICommand;

/// <summary>Hides or shows the template.</summary>
internal sealed class SetScheduleTemplateHiddenCommandHandler(
    IScheduleTemplateRepository repository, SchoolSettingsProvider settingsProvider)
    : ICommandHandler<SetScheduleTemplateHiddenCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(SetScheduleTemplateHiddenCommand command, CancellationToken cancellationToken)
    {
        var template = await repository.GetByIdAsync(command.TemplateId, cancellationToken);
        if (template is null)
            return Result.Failure(ApplicationErrors.NotFound<PaymentScheduleTemplate>());

        if (!command.IsHidden)
        {
            template.Show();
            return Result.Success();
        }

        var settings = await settingsProvider.GetAsync(cancellationToken);
        if (settings.DefaultScheduleTemplateId == template.Id)
            return Result.Failure(ApplicationErrors.Pricing.DefaultTemplateHidden);

        template.Hide();

        return Result.Success();
    }
}
