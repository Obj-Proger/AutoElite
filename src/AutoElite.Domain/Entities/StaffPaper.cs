using AutoElite.Domain.Enums;
using AutoElite.Domain.ValueObjects;

namespace AutoElite.Domain.Entities;

/// <summary>A paper of a member of the staff, such as a driving licence or a medical certificate.</summary>
public sealed class StaffPaper : TermPaper
{
    /// <summary>Gets the identifier of the staff member.</summary>
    public Guid UserId { get; private set; }

    private StaffPaper(Guid id, Guid userId, Guid kindId) : base(id, kindId) => UserId = userId;

    /// <summary>Required by EF Core for entity materialization.</summary>
    private StaffPaper()
    {
    }

    /// <summary>Adds a paper to a staff member.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="kindId">
    /// The kind of the paper, an item of <see cref="SchoolList.StaffPapers"/>; checking that it is in the list is up to the caller.
    /// </param>
    /// <param name="content">The number, the term and the note.</param>
    /// <returns>The paper, or the first validation failure encountered.</returns>
    public static Result<StaffPaper> Add(Guid userId, Guid kindId, PaperContent content)
    {
        var ownerResult = Guard.NotEmpty(userId, DomainErrors.StaffPaper.UserIdEmpty);
        if (ownerResult.IsFailure)
            return Result.Failure<StaffPaper>(ownerResult.Error);

        var kindResult = Guard.NotEmpty(kindId, DomainErrors.TermPaper.KindIdEmpty);
        if (kindResult.IsFailure)
            return Result.Failure<StaffPaper>(kindResult.Error);

        var paper = new StaffPaper(Guid.CreateVersion7(), userId, kindId);
        var contentResult = paper.Update(content);

        return contentResult.IsSuccess ? paper : Result.Failure<StaffPaper>(contentResult.Error);
    }
}
