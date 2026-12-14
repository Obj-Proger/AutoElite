using AutoElite.Client.Api.Models;
using Microsoft.Extensions.Localization;

namespace AutoElite.Web.Learning;

/// <summary>How the tests of a student name the outcome of an attempt.</summary>
internal static class TestTexts
{
    /// <summary>Tells how an attempt ended, or that it is in progress.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The state of the attempt.</param>
    /// <param name="reason">Why it failed, if it did.</param>
    /// <returns>The outcome.</returns>
    public static string OutcomeOf(this IStringLocalizer<WebTexts> L, TestSessionStatus? status, TestFailureReason? reason) =>
        (status, reason) switch
        {
            (TestSessionStatus.Passed, _) => L["Test.Passed"],
            (TestSessionStatus.Failed, TestFailureReason.TooManyMistakes) => L["Test.TooManyMistakes"],
            (TestSessionStatus.Failed, TestFailureReason.TooManyMistakesInBlock) => L["Test.TooManyMistakesInBlock"],
            (TestSessionStatus.Failed, TestFailureReason.MistakeInAddOnQuestion) => L["Test.MistakeInAddOn"],
            (TestSessionStatus.Failed, TestFailureReason.TimeExpired) => L["Test.TimeExpired"],
            (TestSessionStatus.Failed, _) => L["Test.Failed"],
            _ => L["Test.InProgress"]
        };

    /// <summary>Names the state of an attempt in a word, for its badge.</summary>
    /// <param name="L">The texts of the site.</param>
    /// <param name="status">The state of the attempt.</param>
    /// <returns>The state.</returns>
    public static string StateOf(this IStringLocalizer<WebTexts> L, TestSessionStatus? status) => status switch
    {
        TestSessionStatus.Passed => L["Test.Passed"],
        TestSessionStatus.Failed => L["Test.Failed"],
        _ => L["Test.InProgress"]
    };

    /// <summary>Gives the class of the badge of an attempt.</summary>
    /// <param name="status">The state of the attempt.</param>
    /// <returns>The class.</returns>
    public static string ToneOf(TestSessionStatus? status) => status switch
    {
        TestSessionStatus.Passed => "success",
        TestSessionStatus.Failed => "danger",
        _ => "accent"
    };

    /// <summary>Tells whether an attempt can still be answered: in progress, with time left.</summary>
    /// <param name="session">The attempt.</param>
    /// <param name="now">The current moment.</param>
    /// <returns><see langword="true"/> if the attempt goes on.</returns>
    public static bool GoesOn(TestSessionItem? session, DateTimeOffset now) =>
        session is { Status: TestSessionStatus.InProgress, DeadlineUtc: { } deadline } && deadline > now;
}
