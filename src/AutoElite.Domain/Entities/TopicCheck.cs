namespace AutoElite.Domain.Entities;

/// <summary>
/// The short test of a topic that a student takes after studying it on their own: questions drawn from the topics the
/// school chose for it, all answered at once. Passed by the share of right answers the school sets.
/// </summary>
public sealed class TopicCheck : AuditableEntity
{
    /// <summary>The most questions of a check.</summary>
    public const int MaxQuestions = 30;

    // Not read-only, so that the persistence layer can load the stored identifiers into it.
    private List<Guid> _questionIds = [];

    /// <summary>Gets the contract of the student.</summary>
    public Guid ContractId { get; private set; }

    /// <summary>Gets the student.</summary>
    public Guid StudentId { get; private set; }

    /// <summary>Gets the topic of the course.</summary>
    public Guid TopicId { get; private set; }

    /// <summary>Gets the questions, in the order shown.</summary>
    public IReadOnlyList<Guid> QuestionIds => _questionIds.AsReadOnly();

    /// <summary>Gets when the check started, in UTC.</summary>
    public DateTime StartedAtUtc { get; private set; }

    /// <summary>Gets when the answers were sent, in UTC, if they were.</summary>
    public DateTime? SubmittedAtUtc { get; private set; }

    /// <summary>Gets how many answers were right, once sent.</summary>
    public int? CorrectCount { get; private set; }

    /// <summary>Gets whether the check was passed, once the answers were sent.</summary>
    public bool? Passed { get; private set; }

    private TopicCheck(Guid id, Contract contract, Guid topicId, IReadOnlyList<Guid> questionIds, DateTime utcNow) : base(id)
    {
        ContractId = contract.Id;
        StudentId = contract.StudentId;
        TopicId = topicId;
        _questionIds = [.. questionIds];
        StartedAtUtc = utcNow;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private TopicCheck()
    {
    }

    /// <summary>Starts a check of a topic with questions the application drew.</summary>
    /// <param name="contract">The contract of the student.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="questionIds">The questions, distinct, at most <see cref="MaxQuestions"/>.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>The check, or a failure if there are no questions or too many.</returns>
    public static Result<TopicCheck> Start(Contract contract, Guid topicId, IReadOnlyList<Guid> questionIds, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(questionIds);

        if (questionIds.Count is 0 or > MaxQuestions || questionIds.Distinct().Count() != questionIds.Count)
            return Result.Failure<TopicCheck>(DomainErrors.TopicCheck.QuestionsNotValid);

        return new TopicCheck(Guid.CreateVersion7(), contract, topicId, questionIds, utcNow);
    }

    /// <summary>Grades the answers, all at once.</summary>
    /// <param name="questions">The questions of the check, to grade by.</param>
    /// <param name="answers">The chosen option of each question answered; a question left out is wrong.</param>
    /// <param name="passPercent">The share of right answers that passes, in percent.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <returns>Whether the check is passed, or a failure if it was already graded.</returns>
    public Result<bool> Submit(
        IReadOnlyCollection<Question> questions, IReadOnlyDictionary<Guid, Guid> answers, int passPercent, DateTime utcNow)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(answers);

        if (SubmittedAtUtc is not null)
            return Result.Failure<bool>(DomainErrors.TopicCheck.AlreadySubmitted);

        var correct = _questionIds.Count(id =>
            questions.FirstOrDefault(question => question.Id == id) is { } question
            && answers.TryGetValue(id, out var optionId)
            && question.CorrectOption.Id == optionId);

        CorrectCount = correct;
        Passed = correct * 100 >= passPercent * _questionIds.Count;
        SubmittedAtUtc = utcNow;

        return Passed.Value;
    }
}
