using System.Globalization;
using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;
using Microsoft.Kiota.Abstractions;

namespace AutoElite.Web.Paths;

/// <summary>
/// The words of the student's way as the site shows them: the stages, the parts and the outcomes of the exams, and the
/// days and hours the cards of the way write.
/// </summary>
public static class PathTexts
{
    /// <summary>Gets the stages of the way in order, from the start of the training to the licence.</summary>
    public static IReadOnlyList<StudentStage> Steps { get; } =
    [
        StudentStage.Learning, StudentStage.Admitted, StudentStage.InternalExam, StudentStage.InternalExamPassed,
        StudentStage.Certified, StudentStage.StateExam, StudentStage.Licensed
    ];

    /// <summary>Gives the short name of a stage, as a step of the way shows it.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="stage">The stage.</param>
    /// <returns>The name.</returns>
    public static string StepName(this IStringLocalizer<WebTexts> L, StudentStage? stage) => stage switch
    {
        StudentStage.Admitted => L["PathStep.Admitted"],
        StudentStage.InternalExam => L["PathStep.InternalExam"],
        StudentStage.InternalExamPassed => L["PathStep.InternalExamPassed"],
        StudentStage.Certified => L["PathStep.Certified"],
        StudentStage.StateExam => L["PathStep.StateExam"],
        StudentStage.Licensed => L["PathStep.Licensed"],
        StudentStage.Terminated => L["PathStep.Terminated"],
        _ => L["PathStep.Learning"]
    };

    /// <summary>Gives the stage as a badge says it, in the heading of a card and in the list of students.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="stage">The stage.</param>
    /// <returns>The words of the badge.</returns>
    public static string StageName(this IStringLocalizer<WebTexts> L, StudentStage? stage) => stage switch
    {
        StudentStage.Admitted => L["PathStage.Admitted"],
        StudentStage.InternalExam => L["PathStage.InternalExam"],
        StudentStage.InternalExamPassed => L["PathStage.InternalExamPassed"],
        StudentStage.Certified => L["PathStage.Certified"],
        StudentStage.StateExam => L["PathStage.StateExam"],
        StudentStage.Licensed => L["PathStage.Licensed"],
        StudentStage.Terminated => L["PathStage.Terminated"],
        _ => L["PathStage.Learning"]
    };

    /// <summary>Gives a stage as a filter of the list of students names those at it, such as "Допущены".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="stage">The stage.</param>
    /// <returns>The words of the chip.</returns>
    public static string ChipName(this IStringLocalizer<WebTexts> L, StudentStage stage) => stage switch
    {
        StudentStage.Admitted => L["StudentsChip.Admitted"],
        StudentStage.InternalExam => L["StudentsChip.InternalExam"],
        StudentStage.InternalExamPassed => L["StudentsChip.InternalExamPassed"],
        StudentStage.Certified => L["StudentsChip.Certified"],
        StudentStage.StateExam => L["StudentsChip.StateExam"],
        StudentStage.Licensed => L["StudentsChip.Licensed"],
        StudentStage.Terminated => L["StudentsChip.Terminated"],
        _ => L["StudentsChip.Learning"]
    };

    /// <summary>Gives the tone of the badge of a stage: done, under way or closed.</summary>
    /// <param name="stage">The stage.</param>
    /// <returns>The class of the badge.</returns>
    public static string ToneOf(StudentStage? stage) => stage switch
    {
        StudentStage.Admitted or StudentStage.InternalExamPassed or StudentStage.Certified or StudentStage.Licensed => "success",
        StudentStage.InternalExam or StudentStage.StateExam => "warning",
        StudentStage.Terminated => "danger",
        _ => "muted"
    };

    /// <summary>Gives the place of a stage among the steps, or -1 for a contract terminated.</summary>
    /// <param name="stage">The stage.</param>
    /// <returns>The index of the step.</returns>
    public static int IndexOf(StudentStage? stage) => stage is { } value ? Steps.ToList().IndexOf(value) : 0;

    /// <summary>Gives a part of an exam, such as "теория".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="part">The part.</param>
    /// <returns>The name in lower case.</returns>
    public static string PartName(this IStringLocalizer<WebTexts> L, ExamKind? part) =>
        part == ExamKind.Practice ? L["PathPart.Practice"] : L["PathPart.Theory"];

    /// <summary>Gives a part of an exam at the start of a line, such as "Теория".</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="part">The part.</param>
    /// <returns>The name with a capital letter.</returns>
    public static string PartTitle(this IStringLocalizer<WebTexts> L, ExamKind? part)
    {
        var name = L.PartName(part);

        return name.Length == 0 ? name : char.ToUpper(name[0], CultureInfo.CurrentCulture) + name[1..];
    }

    /// <summary>Gives the outcome of an attempt in the traffic police.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="outcome">The outcome.</param>
    /// <returns>The words of the badge.</returns>
    public static string OutcomeName(this IStringLocalizer<WebTexts> L, StateExamOutcome? outcome) => outcome switch
    {
        StateExamOutcome.Passed => L["PathOutcome.Passed"],
        StateExamOutcome.Failed => L["PathOutcome.Failed"],
        StateExamOutcome.NoShow => L["PathOutcome.NoShow"],
        _ => L["PathOutcome.Planned"]
    };

    /// <summary>Gives the tone of the badge of an outcome.</summary>
    /// <param name="outcome">The outcome.</param>
    /// <returns>The class of the badge.</returns>
    public static string ToneOf(StateExamOutcome? outcome) => outcome switch
    {
        StateExamOutcome.Passed => "success",
        StateExamOutcome.Failed or StateExamOutcome.NoShow => "danger",
        _ => "muted"
    };

    /// <summary>Gives a day of the API as a <see cref="DateOnly"/>.</summary>
    /// <param name="day">The day, if any.</param>
    /// <returns>The day, or <see langword="null"/>.</returns>
    public static DateOnly? DayOf(Date? day) => day is { } value ? new DateOnly(value.Year, value.Month, value.Day) : null;

    /// <summary>Gives a day as the API takes it.</summary>
    /// <param name="day">The day, if any.</param>
    /// <returns>The day, or <see langword="null"/>.</returns>
    public static Date? DateOf(DateOnly? day) => day is { } value ? new Date(value.Year, value.Month, value.Day) : null;

    /// <summary>Gives hours as the cards write them: whole, or with a half.</summary>
    /// <param name="hours">The hours.</param>
    /// <returns>The number, such as 48 or 7,5.</returns>
    public static string Hours(double? hours) => (hours ?? 0).ToString("0.#", CultureInfo.CurrentCulture);
}
