namespace AutoElite.Application.Theory;

/// <summary>Persists the classrooms of the branches.</summary>
public interface IClassroomRepository : IRepository<Classroom>
{
    /// <summary>Gets the classrooms, of one branch or of all, in the order of their names.</summary>
    /// <param name="branchId">The branch, or <see langword="null"/> for all.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The classrooms.</returns>
    Task<IReadOnlyList<Classroom>> GetAllAsync(Guid? branchId, CancellationToken cancellationToken = default);

    /// <summary>Tells whether another classroom of the branch has the name.</summary>
    /// <param name="branchId">The branch.</param>
    /// <param name="name">The name.</param>
    /// <param name="exceptId">The classroom to leave out, or <see langword="null"/>.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> if the name is taken.</returns>
    Task<bool> NameTakenAsync(Guid branchId, string name, Guid? exceptId, CancellationToken cancellationToken = default);
}

/// <summary>Persists the school's days off.</summary>
public interface INonWorkingDayRepository : IRepository<NonWorkingDay>
{
    /// <summary>Gets the days off that touch a period, or all of them, in the order of their start.</summary>
    /// <param name="from">The first day, or <see langword="null"/> for no bound.</param>
    /// <param name="to">The last day, or <see langword="null"/> for no bound.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The days off.</returns>
    Task<IReadOnlyList<NonWorkingDay>> GetAsync(DateOnly? from, DateOnly? to, CancellationToken cancellationToken = default);

    /// <summary>Deletes a day off.</summary>
    /// <param name="day">The day off.</param>
    void Remove(NonWorkingDay day);
}

/// <summary>Persists the materials of course topics.</summary>
public interface ITopicMaterialRepository : IRepository<TopicMaterial>
{
    /// <summary>Gets the materials of a topic in the order of their positions.</summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The materials.</returns>
    Task<IReadOnlyList<TopicMaterial>> GetOfTopicAsync(Guid topicId, CancellationToken cancellationToken = default);

    /// <summary>Gets the materials of every topic of a course.</summary>
    /// <param name="courseId">The course.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The materials, by topic and position.</returns>
    Task<IReadOnlyList<TopicMaterial>> GetOfCourseAsync(Guid courseId, CancellationToken cancellationToken = default);

    /// <summary>Gets the material that holds a document, if any.</summary>
    /// <param name="documentId">The document.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The material, or <see langword="null"/>.</returns>
    Task<TopicMaterial?> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Deletes a material.</summary>
    /// <param name="material">The material.</param>
    void Remove(TopicMaterial material);
}

/// <summary>Persists the topics counted to students another way than by attendance.</summary>
public interface ITopicCreditRepository : IRepository<TopicCredit>
{
    /// <summary>Gets the credits of a contract.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The credits.</returns>
    Task<IReadOnlyList<TopicCredit>> GetOfContractAsync(Guid contractId, CancellationToken cancellationToken = default);

    /// <summary>Gets the credits of some contracts.</summary>
    /// <param name="contractIds">The contracts.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The credits.</returns>
    Task<IReadOnlyList<TopicCredit>> GetOfContractsAsync(IReadOnlyCollection<Guid> contractIds, CancellationToken cancellationToken = default);

    /// <summary>Deletes a credit.</summary>
    /// <param name="credit">The credit.</param>
    void Remove(TopicCredit credit);
}

/// <summary>Persists the self-study tests on topics.</summary>
public interface ITopicCheckRepository : IRepository<TopicCheck>
{
    /// <summary>Gets the latest test of a contract on a topic, if any.</summary>
    /// <param name="contractId">The contract.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The test, or <see langword="null"/>.</returns>
    Task<TopicCheck?> GetLatestAsync(Guid contractId, Guid topicId, CancellationToken cancellationToken = default);
}
