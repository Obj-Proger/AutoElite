namespace AutoElite.Domain.Policies;

/// <summary>The conditions the school sets for admission to the internal exam; each one is switched on separately.</summary>
/// <param name="RequireTheory">Whether the student must attend a share of the group's theory lessons.</param>
/// <param name="TheoryPercent">The share of the group's theory lessons to attend, in percent, from 1 to 100.</param>
/// <param name="RequirePracticeHours">Whether the student must drive all the practice hours of the course.</param>
/// <param name="RequireNoDebt">Whether no part of the payment schedule may be overdue.</param>
/// <param name="RequireTests">Whether the last practice tests must be passed.</param>
/// <param name="TestCount">How many of the last practice tests must be passed, from 1 to <see cref="MaxTestCount"/>.</param>
/// <param name="RequireMedicalCertificate">Whether the student must have a valid medical certificate.</param>
public sealed record AdmissionRules(
    bool RequireTheory,
    int TheoryPercent,
    bool RequirePracticeHours,
    bool RequireNoDebt,
    bool RequireTests,
    int TestCount,
    bool RequireMedicalCertificate)
{
    /// <summary>The most practice tests the rules can look back at.</summary>
    public const int MaxTestCount = 10;

    /// <summary>Gets the rules a new school starts with: all but the medical certificate, full theory, three tests.</summary>
    public static AdmissionRules Default { get; } = new(true, 100, true, true, true, 3, false);

    /// <summary>Tells whether the values are in range.</summary>
    /// <returns><see langword="true"/> if the share and the number of tests are in range.</returns>
    public bool IsValid() => TheoryPercent is >= 1 and <= 100 && TestCount is >= 1 and <= MaxTestCount;
}

/// <summary>
/// The rules of the exam in the traffic police that the school uses for hints and reminders. They follow the law, which
/// changes, so the school keeps them as settings.
/// </summary>
/// <param name="RetakeDays">How many days after a failure the next attempt may be taken.</param>
/// <param name="LongRetakeAfterFailures">After how many failures of a part in a row the long wait applies.</param>
/// <param name="LongRetakeMonths">How many months the long wait lasts; 0 means there is none.</param>
/// <param name="TheoryValidMonths">For how many months a passed theory part counts for the driving part.</param>
public sealed record StateExamRules(int RetakeDays, int LongRetakeAfterFailures, int LongRetakeMonths, int TheoryValidMonths)
{
    /// <summary>The longest wait before a retake, in days.</summary>
    public const int MaxRetakeDays = 90;

    /// <summary>The most failures in a row the long wait can wait for.</summary>
    public const int MaxLongRetakeAfterFailures = 10;

    /// <summary>The longest long wait, in months.</summary>
    public const int MaxLongRetakeMonths = 24;

    /// <summary>The longest time a passed theory part can count, in months.</summary>
    public const int MaxTheoryValidMonths = 24;

    /// <summary>
    /// Gets the rules as of the Government decree No. 1097 in the edition in force since 12 May 2026: a retake after 7
    /// days, after the third failure in a row after 6 months, and a passed theory part counts for 6 months.
    /// </summary>
    public static StateExamRules Default { get; } = new(7, 3, 6, 6);

    /// <summary>Tells whether the values are in range.</summary>
    /// <returns><see langword="true"/> if every value is in range.</returns>
    public bool IsValid() =>
        RetakeDays is >= 1 and <= MaxRetakeDays
        && LongRetakeAfterFailures is >= 2 and <= MaxLongRetakeAfterFailures
        && LongRetakeMonths is >= 0 and <= MaxLongRetakeMonths
        && TheoryValidMonths is >= 1 and <= MaxTheoryValidMonths;
}
