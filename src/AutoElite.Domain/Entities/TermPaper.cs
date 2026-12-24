using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A paper that may have a term, such as an insurance or a driving licence. A renewed paper is added as a new one, so the
/// earlier ones stay as history.
/// </summary>
/// <remarks>The scans are documents attached to the paper.</remarks>
public abstract class TermPaper : AuditableEntity
{
    /// <summary>The longest number of a paper.</summary>
    public const int MaxNumberLength = 50;

    /// <summary>The longest note.</summary>
    public const int MaxNoteLength = 500;

    /// <summary>Gets the kind of the paper, an item of a list of the school.</summary>
    public Guid KindId { get; private set; }

    /// <summary>Gets the number of the paper, if given.</summary>
    public string? Number { get; private set; }

    /// <summary>Gets the first day of the paper, if given.</summary>
    public DateOnly? ValidFrom { get; private set; }

    /// <summary>Gets the last day of the paper, or <see langword="null"/> if it has no term.</summary>
    public DateOnly? ValidUntil { get; private set; }

    /// <summary>Gets a note, if given.</summary>
    public string? Note { get; private set; }

    /// <summary>Gets the reminder already sent, as days before the end, or <see langword="null"/> if none was.</summary>
    public int? RemindedDaysBefore { get; private set; }

    /// <summary>Makes a paper of a kind.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="kindId">The kind.</param>
    private protected TermPaper(Guid id, Guid kindId) : base(id) => KindId = kindId;

    /// <summary>Required by EF Core for entity materialization.</summary>
    private protected TermPaper()
    {
    }

    /// <summary>Changes the number, the term and the note; a new term starts the reminders anew.</summary>
    /// <param name="content">The new content.</param>
    /// <returns>A failure if a text is too long or the paper ends before it starts.</returns>
    public Result Update(PaperContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var numberResult = Guard.OptionalText(content.Number, MaxNumberLength, DomainErrors.TermPaper.NumberTooLong);
        if (numberResult.IsFailure)
            return Result.Failure(numberResult.Error);

        var noteResult = Guard.OptionalText(content.Note, MaxNoteLength, DomainErrors.TermPaper.NoteTooLong);
        if (noteResult.IsFailure)
            return Result.Failure(noteResult.Error);

        if (content.ValidUntil < content.ValidFrom)
            return Result.Failure(DomainErrors.TermPaper.EndsBeforeStart);

        if (ValidUntil != content.ValidUntil)
            RemindedDaysBefore = null;

        Number = numberResult.Value;
        ValidFrom = content.ValidFrom;
        ValidUntil = content.ValidUntil;
        Note = noteResult.Value;

        return Result.Success();
    }

    /// <summary>
    /// Records that a reminder about the end of the paper is sent today, if one is due that has not been sent. After a
    /// pause of the reminders only the latest due one is sent.
    /// </summary>
    /// <param name="today">The current day.</param>
    /// <param name="reminderDays">How many days before the end the reminders are sent.</param>
    /// <returns><see langword="true"/> if the caller must send the reminder.</returns>
    public bool TryRemind(DateOnly today, IReadOnlyList<int> reminderDays)
    {
        ArgumentNullException.ThrowIfNull(reminderDays);

        if (ValidUntil?.DayNumber - today.DayNumber is not (>= 0 and var daysLeft))
            return false;

        var due = reminderDays.Where(days => daysLeft <= days).Cast<int?>().Min();
        if (due is null || RemindedDaysBefore <= due)
            return false;

        RemindedDaysBefore = due;

        return true;
    }

    /// <summary>Tells how close the end of a paper is.</summary>
    /// <param name="validUntil">The last day of the paper, or <see langword="null"/> if it has no term.</param>
    /// <param name="today">The current day.</param>
    /// <param name="warningDays">How many days before its end a paper counts as ending soon.</param>
    /// <returns>The state of the term.</returns>
    public static DueState StateOf(DateOnly? validUntil, DateOnly today, int warningDays) => validUntil switch
    {
        null => DueState.Fine,
        { } day when day < today => DueState.Overdue,
        { } day when day.DayNumber - today.DayNumber <= warningDays => DueState.Soon,
        _ => DueState.Fine
    };
}
