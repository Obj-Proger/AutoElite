using System.Globalization;
using System.Resources;

namespace AutoElite.Application.Common.Localization;

/// <summary>The texts of the tasks the system sets itself, in the language of their assignee.</summary>
internal static class SystemTaskTexts
{
    /// <summary>A document of a vehicle ends: {0} is the document, {1} the vehicle.</summary>
    public const string VehiclePaper = "VehiclePaper";

    /// <summary>A document of the assignee ends: {0} is the document.</summary>
    public const string StaffPaper = "StaffPaper";

    /// <summary>The details of a task about a document: {0} is the last day it is valid.</summary>
    public const string PaperEnds = "PaperEnds";

    /// <summary>A service of a vehicle is due: {0} is the work, {1} the vehicle.</summary>
    public const string Maintenance = "Maintenance";

    /// <summary>The details of a task about a service: {0} is the day it was last done, {1} the mileage then.</summary>
    public const string MaintenanceLast = "MaintenanceLast";

    private static readonly ResourceManager _resources =
        new("AutoElite.Application.Common.Localization.SystemTaskTexts", typeof(SystemTaskTexts).Assembly);

    /// <summary>Gets a text.</summary>
    /// <param name="key">One of the constants.</param>
    /// <param name="culture">The culture of the assignee.</param>
    /// <param name="arguments">The values of the placeholders.</param>
    /// <exception cref="InvalidOperationException">The text is missing.</exception>
    public static string Get(string key, CultureInfo culture, params object?[] arguments) =>
        string.Format(
            culture,
            _resources.GetString(key, culture) ?? throw new InvalidOperationException($"The task text '{key}' is missing."),
            arguments);
}
