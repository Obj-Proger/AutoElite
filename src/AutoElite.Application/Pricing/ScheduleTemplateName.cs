using System.Globalization;
using System.Resources;

namespace AutoElite.Application.Pricing;

/// <summary>
/// The name of a payment schedule template: the name the school gave it, or, for a built-in template that was not
/// renamed, its translated name from the list texts.
/// </summary>
internal static class ScheduleTemplateName
{
    private static readonly ResourceManager _resources =
        new("AutoElite.Application.Common.Localization.ListTexts", typeof(ScheduleTemplateName).Assembly);

    /// <summary>Gets the name of a template in the current culture.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The name.</returns>
    public static string Of(PaymentScheduleTemplate template)
    {
        ArgumentNullException.ThrowIfNull(template);

        if (template.CustomName is not null)
            return template.CustomName;

        var key = $"ScheduleTemplates.{template.Code}";

        return _resources.GetString(key, CultureInfo.CurrentUICulture)
            ?? throw new InvalidOperationException($"The name of the built-in schedule template '{key}' is missing.");
    }
}
