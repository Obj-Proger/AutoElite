using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Contracts;

/// <summary>
/// The terms of a contract being drawn up: the course and its price, the gearbox, the dates and the number, as the form
/// holds them while they are filled in.
/// </summary>
public sealed class ContractTerms
{
    /// <summary>Gets or sets the identifier of the chosen course as text, empty while none is chosen.</summary>
    public string CourseId { get; set; } = string.Empty;

    /// <summary>Gets or sets the gearbox the student learns on.</summary>
    public Transmission Transmission { get; set; } = Transmission.Manual;

    /// <summary>Gets or sets the first day of the training.</summary>
    public DateOnly? Start { get; set; }

    /// <summary>Gets or sets the last day of the training.</summary>
    public DateOnly? End { get; set; }

    /// <summary>Gets or sets the price, which starts as the price of the course.</summary>
    public decimal? Price { get; set; }

    /// <summary>Gets or sets the number of the contract; empty to have the next number given.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>Gets the identifier of the chosen course, or <see langword="null"/> while none is chosen.</summary>
    public Guid? Course => Guid.TryParse(CourseId, out var id) ? id : null;

    /// <summary>Gets the start as the API takes it.</summary>
    public Date? StartDate => Start is { } day ? new Date(day.Year, day.Month, day.Day) : null;

    /// <summary>Gets the end as the API takes it.</summary>
    public Date? EndDate => End is { } day ? new Date(day.Year, day.Month, day.Day) : null;

    /// <summary>Gets the number as the API takes it, <see langword="null"/> to have the next one given.</summary>
    public string? NumberOrNext => string.IsNullOrWhiteSpace(Number) ? null : Number.Trim();

    /// <summary>Chooses a course and takes its price.</summary>
    /// <param name="course">The course, or <see langword="null"/> to choose none.</param>
    public void Choose(CourseListItem? course)
    {
        CourseId = course?.Id?.ToString() ?? string.Empty;
        Price = (decimal?)course?.PriceAmount;
    }

    /// <summary>Gives what is still to be filled in, or <see langword="null"/> when the terms are complete.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <returns>The message for the user, or <see langword="null"/>.</returns>
    public string? Missing(IStringLocalizer<WebTexts> L)
    {
        if (Course is null)
            return L["Conversion.MissingCourse"];
        if (Start is null || End is null)
            return L["Conversion.MissingDates"];
        if (End <= Start)
            return L["Conversion.EndBeforeStart"];

        return null;
    }
}
