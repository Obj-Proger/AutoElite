namespace AutoElite.Domain.Entities;

/// <summary>A comment on a staff task. Part of the task aggregate.</summary>
public sealed class StaffTaskComment : BaseEntity
{
    /// <summary>The longest comment.</summary>
    public const int MaxTextLength = 2000;

    /// <summary>Gets who wrote the comment.</summary>
    public Guid AuthorId { get; private set; }

    /// <summary>Gets the text.</summary>
    public string Text { get; private set; } = null!;

    /// <summary>Gets when the comment was written, in UTC.</summary>
    public DateTime WrittenAtUtc { get; private set; }

    private StaffTaskComment(Guid id, Guid authorId, string text, DateTime writtenAtUtc) : base(id)
    {
        AuthorId = authorId;
        Text = text;
        WrittenAtUtc = writtenAtUtc;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private StaffTaskComment()
    {
    }

    /// <summary>Writes a comment.</summary>
    internal static Result<StaffTaskComment> Create(Guid authorId, string? text, DateTime utcNow)
    {
        var authorResult = Guard.NotEmpty(authorId, DomainErrors.StaffTask.UserIdEmpty);
        if (authorResult.IsFailure)
            return Result.Failure<StaffTaskComment>(authorResult.Error);

        var textResult = Guard.RequiredText(
            text, MaxTextLength, DomainErrors.StaffTask.CommentEmpty, DomainErrors.StaffTask.CommentTooLong);

        return textResult.IsSuccess
            ? new StaffTaskComment(Guid.CreateVersion7(), authorId, textResult.Value, utcNow)
            : Result.Failure<StaffTaskComment>(textResult.Error);
    }
}
