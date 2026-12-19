using AutoElite.Application.Contracts;
using AutoElite.Application.Courses;
using AutoElite.Application.Documents;

namespace AutoElite.Application.Theory;

/// <summary>Tells whether a student may read the file of a topic material.</summary>
internal sealed class TopicMaterialAccess(
    ITopicMaterialRepository materialRepository,
    IContractRepository contractRepository,
    ICourseRepository courseRepository,
    TheoryBooks books,
    ICurrentUser currentUser)
{
    /// <summary>Tells whether the document is the file of a material open to the calling student.</summary>
    /// <param name="document">The document.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns><see langword="true"/> if the student may read it.</returns>
    public async Task<bool> IsOpenToStudentAsync(Document document, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (document.Owner.Kind != EntityKind.CourseTopic || !currentUser.IsInRole(UserRole.Student) || currentUser.UserId is not { } studentId)
            return false;

        var material = await materialRepository.GetByDocumentAsync(document.Id, cancellationToken);
        if (material is null)
            return false;

        var course = await courseRepository.GetByIdAsync(material.CourseId, cancellationToken);
        if (course is null)
            return false;

        var contracts = (await contractRepository.GetOpenOfStudentAsync(studentId, cancellationToken))
            .Where(contract => contract.CourseId == course.Id)
            .ToList();
        if (contracts.Count == 0)
            return false;

        var book = await books.LoadAsync(course, [.. contracts.Select(contract => contract.Id)], cancellationToken);

        return contracts.Any(contract => book.For(contract.Id).IsMaterialOpen(material.TopicId, book.Rules, book.UtcNow));
    }
}

/// <summary>What a material holds.</summary>
/// <param name="Kind">What it is; fixed once added.</param>
/// <param name="Title">Its title.</param>
/// <param name="Url">The link of a link or a video.</param>
/// <param name="Body">The text of an article, in a subset of Markdown.</param>
/// <param name="DocumentId">The file of a file material, attached to the topic beforehand.</param>
/// <param name="Minutes">How long it takes to study, if given.</param>
public sealed record TopicMaterialInput(MaterialKind Kind, string Title, string? Url, string? Body, Guid? DocumentId, int? Minutes)
{
    /// <summary>Makes the content of the input.</summary>
    /// <returns>The content.</returns>
    public MaterialContent ToContent() => new(Title, Url, Body, DocumentId, Minutes);
}

/// <summary>Gets the materials of a topic, for those who prepare them.</summary>
/// <param name="CourseId">The course.</param>
/// <param name="TopicId">The topic.</param>
[RequireRoles(UserRole.Administrator, UserRole.Manager, UserRole.TheoryInstructor)]
public sealed record GetTopicMaterialsQuery(Guid CourseId, Guid TopicId) : IQuery<IReadOnlyList<TopicMaterialItem>>;

/// <summary>Handles <see cref="GetTopicMaterialsQuery"/>.</summary>
internal sealed class GetTopicMaterialsQueryHandler(ICourseRepository courseRepository, ITopicMaterialRepository materialRepository, TheoryViews views)
    : IQueryHandler<GetTopicMaterialsQuery, IReadOnlyList<TopicMaterialItem>>
{
    /// <inheritdoc />
    public async Task<Result<IReadOnlyList<TopicMaterialItem>>> Handle(GetTopicMaterialsQuery query, CancellationToken cancellationToken)
    {
        var course = await courseRepository.GetByIdAsync(query.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<IReadOnlyList<TopicMaterialItem>>(ApplicationErrors.NotFound<Course>());

        if (course.Topics.All(topic => topic.Id != query.TopicId))
            return Result.Failure<IReadOnlyList<TopicMaterialItem>>(DomainErrors.Course.TopicNotFound);

        return Result.Success(await views.MaterialsAsync(await materialRepository.GetOfTopicAsync(query.TopicId, cancellationToken), cancellationToken));
    }
}

/// <summary>Adds a material to a topic, after its others.</summary>
/// <param name="CourseId">The course.</param>
/// <param name="TopicId">The topic.</param>
/// <param name="Material">What it holds.</param>
[RequireRoles(UserRole.Administrator, UserRole.TheoryInstructor)]
public sealed record AddTopicMaterialCommand(Guid CourseId, Guid TopicId, TopicMaterialInput Material) : ICommand<Guid>;

/// <summary>Handles <see cref="AddTopicMaterialCommand"/>.</summary>
internal sealed class AddTopicMaterialCommandHandler(
    ICourseRepository courseRepository, ITopicMaterialRepository materialRepository, IDocumentRepository documentRepository)
    : ICommandHandler<AddTopicMaterialCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Result<Guid>> Handle(AddTopicMaterialCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Material);
        var course = await courseRepository.GetByIdAsync(command.CourseId, cancellationToken);
        if (course is null)
            return Result.Failure<Guid>(ApplicationErrors.NotFound<Course>());

        var documentResult = await MaterialDocuments.CheckAsync(documentRepository, command.TopicId, command.Material.DocumentId, cancellationToken);
        if (documentResult.IsFailure)
            return Result.Failure<Guid>(documentResult.Error);

        var existing = await materialRepository.GetOfTopicAsync(command.TopicId, cancellationToken);
        var position = existing.Count == 0 ? 1 : existing.Max(material => material.Position) + 1;
        var materialResult = TopicMaterial.Create(course, command.TopicId, command.Material.Kind, command.Material.ToContent(), position);
        if (materialResult.IsFailure)
            return Result.Failure<Guid>(materialResult.Error);

        materialRepository.Add(materialResult.Value);

        return materialResult.Value.Id;
    }
}

/// <summary>Changes what a material holds; its kind stays.</summary>
/// <param name="MaterialId">The material.</param>
/// <param name="Material">What it holds.</param>
[RequireRoles(UserRole.Administrator, UserRole.TheoryInstructor)]
public sealed record UpdateTopicMaterialCommand(Guid MaterialId, TopicMaterialInput Material) : ICommand;

/// <summary>Handles <see cref="UpdateTopicMaterialCommand"/>.</summary>
internal sealed class UpdateTopicMaterialCommandHandler(ITopicMaterialRepository materialRepository, IDocumentRepository documentRepository)
    : ICommandHandler<UpdateTopicMaterialCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(UpdateTopicMaterialCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command.Material);
        var material = await materialRepository.GetByIdAsync(command.MaterialId, cancellationToken);
        if (material is null)
            return Result.Failure(ApplicationErrors.NotFound<TopicMaterial>());

        var documentResult = await MaterialDocuments.CheckAsync(documentRepository, material.TopicId, command.Material.DocumentId, cancellationToken);

        return documentResult.IsFailure ? documentResult : material.Update(command.Material.ToContent());
    }
}

/// <summary>Moves a material to another position among the materials of its topic.</summary>
/// <param name="MaterialId">The material.</param>
/// <param name="Position">The new position, from 1.</param>
[RequireRoles(UserRole.Administrator, UserRole.TheoryInstructor)]
public sealed record MoveTopicMaterialCommand(Guid MaterialId, int Position) : ICommand;

/// <summary>Handles <see cref="MoveTopicMaterialCommand"/>.</summary>
internal sealed class MoveTopicMaterialCommandHandler(ITopicMaterialRepository materialRepository) : ICommandHandler<MoveTopicMaterialCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(MoveTopicMaterialCommand command, CancellationToken cancellationToken)
    {
        var material = await materialRepository.GetByIdAsync(command.MaterialId, cancellationToken);
        if (material is null)
            return Result.Failure(ApplicationErrors.NotFound<TopicMaterial>());

        var ordered = (await materialRepository.GetOfTopicAsync(material.TopicId, cancellationToken)).Where(item => item.Id != material.Id).ToList();
        ordered.Insert(Math.Clamp(command.Position, 1, ordered.Count + 1) - 1, material);
        for (var index = 0; index < ordered.Count; index++)
            ordered[index].MoveTo(index + 1);

        return Result.Success();
    }
}

/// <summary>Removes a material; its file stays attached to the topic.</summary>
/// <param name="MaterialId">The material.</param>
[RequireRoles(UserRole.Administrator, UserRole.TheoryInstructor)]
public sealed record RemoveTopicMaterialCommand(Guid MaterialId) : ICommand;

/// <summary>Handles <see cref="RemoveTopicMaterialCommand"/>.</summary>
internal sealed class RemoveTopicMaterialCommandHandler(ITopicMaterialRepository materialRepository) : ICommandHandler<RemoveTopicMaterialCommand>
{
    /// <inheritdoc />
    public async Task<Result> Handle(RemoveTopicMaterialCommand command, CancellationToken cancellationToken)
    {
        var material = await materialRepository.GetByIdAsync(command.MaterialId, cancellationToken);
        if (material is null)
            return Result.Failure(ApplicationErrors.NotFound<TopicMaterial>());

        materialRepository.Remove(material);

        return Result.Success();
    }
}

/// <summary>Checks that the file of a material is attached to its topic.</summary>
internal static class MaterialDocuments
{
    /// <summary>Checks the file of a material.</summary>
    /// <param name="documentRepository">The documents.</param>
    /// <param name="topicId">The topic.</param>
    /// <param name="documentId">The file, if any.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>Success, or why the file does not fit.</returns>
    public static async Task<Result> CheckAsync(
        IDocumentRepository documentRepository, Guid topicId, Guid? documentId, CancellationToken cancellationToken)
    {
        if (documentId is not { } id)
            return Result.Success();

        var document = await documentRepository.GetByIdAsync(id, cancellationToken);

        return document is { IsDeleted: false } && document.Owner.Kind == EntityKind.CourseTopic && document.Owner.Id == topicId
            ? Result.Success()
            : Result.Failure(ApplicationErrors.Theory.DocumentNotOfTopic);
    }
}
