using AutoElite.Domain.Enums;

namespace AutoElite.Domain.Entities;

/// <summary>
/// A topic counted for a student another way than by attending its lessons: studied on their own with the test passed, or
/// made up with an instructor. One per contract and topic. Making up with another group needs no credit: the presence of
/// the guest counts by itself.
/// </summary>
public sealed class TopicCredit : AuditableEntity
{
    /// <summary>The longest comment.</summary>
    public const int MaxCommentLength = 500;

    /// <summary>Gets the contract of the student.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the student.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the topic of the course.</summary>
    public Guid TopicId { get; private set; }

    /// <summary>Gets how the topic was counted.</summary>
    public TopicCreditKind Kind { get; private set; }

    /// <summary>Gets the day the topic was counted.</summary>
    public DateOnly CreditedOn { get; private set; }

    /// <summary>Gets who counted the topic: the instructor, or the student by passing the test.</summary>
    public Guid CreditedByUserId { get; private set; }

    /// <summary>Gets the passed check of a topic studied on one's own.</summary>
    public Guid? CheckId { get; private set; }

    /// <summary>Gets a comment, for example how the topic was made up.</summary>
    public string? Comment { get; private set; }

    private TopicCredit(Guid id, Contract contract, Guid topicId) : base(id)
    {
        ContractId = contract.Id;
        StudentId = contract.StudentId;
        TopicId = topicId;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private TopicCredit()
    {
    }

    /// <summary>Counts a topic that an instructor made up with the student.</summary>
    /// <param name="contract">The contract of the student.</param>
    /// <param name="course">The course of the contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="creditedOn">The day it was made up.</param>
    /// <param name="comment">How it was made up, if said.</param>
    /// <param name="userId">The instructor or manager.</param>
    /// <returns>The credit, or the first validation failure.</returns>
    public static Result<TopicCredit> Individual(
        Contract contract, Course course, Guid topicId, DateOnly creditedOn, string? comment, Guid userId)
    {
        var checkResult = Check(contract, course, topicId);
        if (checkResult.IsFailure)
            return Result.Failure<TopicCredit>(checkResult.Error);

        var commentResult = Guard.OptionalText(comment, MaxCommentLength, DomainErrors.TopicCredit.CommentTooLong);
        if (commentResult.IsFailure)
            return Result.Failure<TopicCredit>(commentResult.Error);

        return new TopicCredit(Guid.CreateVersion7(), contract, topicId)
        {
            Kind = TopicCreditKind.Individual,
            CreditedOn = creditedOn,
            CreditedByUserId = userId,
            Comment = commentResult.Value
        };
    }

    /// <summary>Counts a topic that the student studied on their own, by their passed check or without one.</summary>
    /// <param name="contract">The contract of the student.</param>
    /// <param name="course">The course of the contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="check">The passed check of the topic, or <see langword="null"/> for a topic without questions.</param>
    /// <param name="creditedOn">The day it was studied.</param>
    /// <returns>The credit, or a failure if the check is not the student's passed check of the topic.</returns>
    public static Result<TopicCredit> SelfStudy(Contract contract, Course course, Guid topicId, TopicCheck? check, DateOnly creditedOn)
    {
        var checkResult = Check(contract, course, topicId);
        if (checkResult.IsFailure)
            return Result.Failure<TopicCredit>(checkResult.Error);

        if (check is not null && (check.ContractId != contract.Id || check.TopicId != topicId || check.Passed != true))
            return Result.Failure<TopicCredit>(DomainErrors.TopicCredit.CheckNotPassed);

        return new TopicCredit(Guid.CreateVersion7(), contract, topicId)
        {
            Kind = TopicCreditKind.SelfStudy,
            CreditedOn = creditedOn,
            CreditedByUserId = contract.StudentId,
            CheckId = check?.Id
        };
    }

    private static Result Check(Contract contract, Course course, Guid topicId)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(course);

        if (contract.CourseId != course.Id)
            return Result.Failure(DomainErrors.TopicCredit.CourseMismatch);

        if (course.Topics.All(topic => topic.Id != topicId))
            return Result.Failure(DomainErrors.Course.TopicNotFound);

        return contract.Status == ContractStatus.Active ? Result.Success() : Result.Failure(DomainErrors.TopicCredit.ContractNotActive);
    }
}
