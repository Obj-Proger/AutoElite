using System.Globalization;
using AutoElite.Client.Api.Models;
using AutoElite.Mobile.Controls;
using AutoElite.Mobile.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Mobile.Pages;

/// <summary>Names the stages of the way of a student, the parts of the exams and their outcomes in the app.</summary>
internal static class PathTexts
{
    /// <summary>Gets the stages of the way in their order, without the termination of the contract.</summary>
    public static IReadOnlyList<StudentStage> Steps { get; } =
    [
        StudentStage.Learning, StudentStage.Admitted, StudentStage.InternalExam, StudentStage.InternalExamPassed,
        StudentStage.Certified, StudentStage.StateExam, StudentStage.Licensed
    ];

    /// <summary>Names a stage as it stands on a pill.</summary>
    /// <param name="stage">The stage.</param>
    /// <returns>The name, in the language of the device.</returns>
    public static string StageName(StudentStage? stage) => stage switch
    {
        StudentStage.Admitted => AppTexts.Get("PathStage.Admitted"),
        StudentStage.InternalExam => AppTexts.Get("PathStage.InternalExam"),
        StudentStage.InternalExamPassed => AppTexts.Get("PathStage.InternalExamPassed"),
        StudentStage.Certified => AppTexts.Get("PathStage.Certified"),
        StudentStage.StateExam => AppTexts.Get("PathStage.StateExam"),
        StudentStage.Licensed => AppTexts.Get("PathStage.Licensed"),
        StudentStage.Terminated => AppTexts.Get("PathStage.Terminated"),
        _ => AppTexts.Get("PathStage.Learning")
    };

    /// <summary>The tone of a stage: done steps are green, exams under way amber, a terminated contract red.</summary>
    /// <param name="stage">The stage.</param>
    /// <returns>The tone.</returns>
    public static StatusTone ToneOf(StudentStage? stage) => stage switch
    {
        StudentStage.Admitted or StudentStage.InternalExamPassed or StudentStage.Certified or StudentStage.Licensed => StatusTone.Success,
        StudentStage.InternalExam or StudentStage.StateExam => StatusTone.Warning,
        StudentStage.Terminated => StatusTone.Danger,
        _ => StatusTone.Neutral
    };

    /// <summary>Names a part of an exam with a capital letter, as a title.</summary>
    /// <param name="part">The part.</param>
    /// <returns>The name.</returns>
    public static string PartTitle(ExamKind? part) =>
        part == ExamKind.Practice ? AppTexts.Get("PathPart.Practice") : AppTexts.Get("PathPart.Theory");

    /// <summary>Names the outcome of an attempt at the exam in the traffic police.</summary>
    /// <param name="outcome">The outcome.</param>
    /// <returns>The name.</returns>
    public static string OutcomeName(StateExamOutcome? outcome) => outcome switch
    {
        StateExamOutcome.Passed => AppTexts.Get("PathOutcome.Passed"),
        StateExamOutcome.Failed => AppTexts.Get("PathOutcome.Failed"),
        StateExamOutcome.NoShow => AppTexts.Get("PathOutcome.NoShow"),
        _ => AppTexts.Get("PathOutcome.Planned")
    };

    /// <summary>The tone of an outcome.</summary>
    /// <param name="outcome">The outcome.</param>
    /// <returns>The tone.</returns>
    public static StatusTone ToneOf(StateExamOutcome? outcome) => outcome switch
    {
        StateExamOutcome.Passed => StatusTone.Success,
        StateExamOutcome.Failed or StateExamOutcome.NoShow => StatusTone.Danger,
        _ => StatusTone.Neutral
    };

    /// <summary>Converts a day of the API.</summary>
    /// <param name="day">The day, if any.</param>
    /// <returns>The day, or <see langword="null"/>.</returns>
    public static DateOnly? DayOf(Date? day) => day is { } value ? new DateOnly(value.Year, value.Month, value.Day) : null;

    /// <summary>Writes a day shortly, with the year only when it is not the current one: «15 янв», «15 янв 2027».</summary>
    /// <param name="day">The day.</param>
    /// <param name="today">The current day.</param>
    /// <returns>The day, or an empty string.</returns>
    public static string Short(DateOnly? day, DateOnly today) => day is { } value
        ? value.ToString(value.Year == today.Year ? "d MMM" : "d MMM yyyy", CultureInfo.CurrentCulture).Replace(".", string.Empty, StringComparison.Ordinal)
        : string.Empty;

    /// <summary>Writes a number of hours with at most one decimal.</summary>
    /// <param name="hours">The hours.</param>
    /// <returns>The hours.</returns>
    public static string Hours(double? hours) => (hours ?? 0).ToString("0.#", CultureInfo.CurrentCulture);

    /// <summary>Writes a count that the API gives as a number.</summary>
    /// <param name="value">The count.</param>
    /// <returns>The count, rounded.</returns>
    public static string Whole(double? value) => ((int)Math.Round(value ?? 0)).ToString(CultureInfo.CurrentCulture);
}
