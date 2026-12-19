using AutoElite.Application.Documents;
using AutoElite.Application.Users;

namespace AutoElite.Application.Theory;

/// <summary>Turns the theory of students and groups into the read models of the pages.</summary>
internal sealed class TheoryViews(
    IClassroomRepository classroomRepository,
    ITopicMaterialRepository materialRepository,
    IUserRepository userRepository,
    IDocumentRepository documentRepository)
{
    /// <summary>Gets the names of the classrooms.</summary>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The names by classroom.</returns>
    public async Task<IReadOnlyDictionary<Guid, string>> ClassroomNamesAsync(CancellationToken cancellationToken) =>
        (await classroomRepository.GetAllAsync(null, cancellationToken)).ToDictionary(classroom => classroom.Id, classroom => classroom.Name);

    /// <summary>Gets the names of users.</summary>
    /// <param name="ids">The users.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The names by user.</returns>
    public async Task<IReadOnlyDictionary<Guid, string>> UserNamesAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        Guid[] distinct = [.. ids.Distinct()];
        if (distinct.Length == 0)
            return new Dictionary<Guid, string>();

        var users = await userRepository.GetByIdsAsync(distinct, cancellationToken);

        return users.ToDictionary(user => user.Id, user => user.FullName.ToString());
    }

    /// <summary>Describes a lesson.</summary>
    /// <param name="lesson">The lesson.</param>
    /// <param name="group">Its group.</param>
    /// <param name="course">The course.</param>
    /// <param name="classroomNames">The names of the classrooms.</param>
    /// <param name="rules">The school's rules.</param>
    /// <param name="utcNow">The current UTC time.</param>
    /// <param name="isGuest">Whether the student comes as a guest.</param>
    /// <param name="isPresent">The student's mark, if any.</param>
    /// <returns>The item.</returns>
    public static ProgrammeLessonItem Lesson(
        TheoryLesson lesson,
        StudyGroup group,
        Course course,
        IReadOnlyDictionary<Guid, string> classroomNames,
        TheoryRules rules,
        DateTime utcNow,
        bool isGuest = false,
        bool? isPresent = null)
    {
        ArgumentNullException.ThrowIfNull(lesson);
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(rules);

        var online = lesson.Format == LessonFormat.Online && lesson.Status != TheoryLessonStatus.Cancelled;
        var joinFrom = online ? lesson.Time.StartUtc.AddMinutes(-rules.JoinLeadMinutes) : (DateTime?)null;
        var joinUrl = online && utcNow >= joinFrom && utcNow < lesson.Time.EndUtc ? lesson.VideoLink ?? group.VideoLink : null;

        return new ProgrammeLessonItem(
            lesson.Id,
            group.Id,
            group.Name,
            lesson.Time.StartUtc,
            lesson.Time.EndUtc,
            lesson.Status,
            lesson.Format,
            lesson.ClassroomId is { } classroomId ? classroomNames.GetValueOrDefault(classroomId) : null,
            Parts(lesson.Parts, course),
            lesson.AcademicHours,
            isGuest,
            isPresent,
            joinUrl,
            joinFrom);
    }

    /// <summary>Describes the parts of topics of a lesson.</summary>
    /// <param name="parts">The parts.</param>
    /// <param name="course">The course.</param>
    /// <returns>The items.</returns>
    public static IReadOnlyList<LessonPartItem> Parts(IEnumerable<LessonTopicPart> parts, Course course)
    {
        ArgumentNullException.ThrowIfNull(course);

        return
        [
            .. parts.Select(part =>
            {
                var topic = course.Topics.FirstOrDefault(item => item.Id == part.TopicId);

                return new LessonPartItem(part.TopicId, topic?.Title ?? string.Empty, part.FirstHour, part.LastHour, topic?.AcademicHours ?? 0);
            })
        ];
    }

    /// <summary>Describes where a student stands on the theory.</summary>
    /// <param name="book">The book the student's theory was worked out of.</param>
    /// <param name="theory">The student's theory.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The details.</returns>
    public async Task<StudentTheoryDetails> StudentAsync(TheoryBook book, StudentTheory theory, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(theory);

        var classroomNames = await ClassroomNamesAsync(cancellationToken);
        var materialCounts = (await materialRepository.GetOfCourseAsync(book.Course.Id, cancellationToken))
            .GroupBy(material => material.TopicId)
            .ToDictionary(group => group.Key, group => group.Count());
        var names = await UserNamesAsync(theory.Credits.Select(credit => credit.CreditedByUserId), cancellationToken);

        var lessons = theory.Lessons
            .Where(entry => entry.Lesson.Status != TheoryLessonStatus.Cancelled
                && entry.Lesson.Time.EndUtc > book.UtcNow
                && (entry.View.IsCurrentGroup || entry.IsGuest))
            .Select(entry => Lesson(
                entry.Lesson, entry.Group, book.Course, classroomNames, book.Rules, book.UtcNow, entry.IsGuest, entry.View.Present))
            .ToList();

        var groups = book.Groups
            .SelectMany(group => group.Enrollments
                .Where(enrollment => enrollment.ContractId == theory.ContractId)
                .Select(enrollment => new ProgrammeGroupItem(
                    group.Id, group.Name, group.Format, enrollment.EnrolledAtUtc, enrollment.WithdrawnAtUtc,
                    enrollment.TransferredFromGroupId)))
            .OrderByDescending(item => item.EnrolledAtUtc)
            .ToList();

        return new StudentTheoryDetails(
            theory.ContractId,
            book.Course.Id,
            book.Course.Name,
            groups.FirstOrDefault(item => item.WithdrawnAtUtc is null),
            theory.Progress.PlannedHours,
            theory.Progress.CountedHours,
            theory.Progress.MissedHours,
            book.Rules.AcademicHourMinutes,
            [.. Topics(book, theory, materialCounts)],
            lessons,
            Ways(book.Rules),
            [.. theory.Credits.OrderBy(credit => credit.CreditedOn).Select(credit => Credit(credit, book.Course, names))],
            groups);
    }

    /// <summary>Describes where a student stands on each topic.</summary>
    /// <param name="book">The book.</param>
    /// <param name="theory">The student's theory.</param>
    /// <param name="materialCounts">How many materials each topic has.</param>
    /// <returns>The items, in order.</returns>
    public static IEnumerable<ProgrammeTopicItem> Topics(
        TheoryBook book, StudentTheory theory, IReadOnlyDictionary<Guid, int> materialCounts)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(theory);

        foreach (var topic in book.Course.OrderedTopics)
        {
            var progress = theory.Topic(topic.Id)!;

            yield return new ProgrammeTopicItem(
                topic.Id,
                topic.Position,
                topic.Title,
                topic.AcademicHours,
                progress.State,
                progress.AttendedHours,
                progress.CoveredHours,
                progress.ScheduledHours,
                progress.MissedHours,
                progress.Credit,
                progress.NextLessonUtc,
                theory.IsMaterialOpen(topic.Id, book.Rules, book.UtcNow),
                materialCounts.GetValueOrDefault(topic.Id));
        }
    }

    /// <summary>Describes the ways of making up a topic the school allows.</summary>
    /// <param name="rules">The school's rules.</param>
    /// <returns>The ways.</returns>
    public static MakeUpWays Ways(TheoryRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);

        return new(rules.SelfStudyCredit, rules.SelfStudyPassPercent, rules.GroupMakeUp, rules.IndividualMakeUp);
    }

    /// <summary>Describes a credit.</summary>
    /// <param name="credit">The credit.</param>
    /// <param name="course">The course.</param>
    /// <param name="names">The names of the users.</param>
    /// <returns>The item.</returns>
    public static TopicCreditItem Credit(TopicCredit credit, Course course, IReadOnlyDictionary<Guid, string> names)
    {
        ArgumentNullException.ThrowIfNull(credit);
        ArgumentNullException.ThrowIfNull(course);

        return new TopicCreditItem(
            credit.Id,
            credit.TopicId,
            course.Topics.FirstOrDefault(topic => topic.Id == credit.TopicId)?.Title ?? string.Empty,
            credit.Kind,
            credit.CreditedOn,
            names.GetValueOrDefault(credit.CreditedByUserId),
            credit.Comment);
    }

    /// <summary>Describes materials, with the names and sizes of their files.</summary>
    /// <param name="materials">The materials.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The items, in the order given.</returns>
    public async Task<IReadOnlyList<TopicMaterialItem>> MaterialsAsync(
        IReadOnlyList<TopicMaterial> materials, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(materials);

        Guid[] documentIds = [.. materials.Select(material => material.DocumentId).OfType<Guid>()];
        var documents = documentIds.Length == 0
            ? new Dictionary<Guid, Document>()
            : (await documentRepository.GetByIdsAsync(documentIds, cancellationToken)).ToDictionary(document => document.Id);

        return
        [
            .. materials.Select(material =>
            {
                var document = material.DocumentId is { } id ? documents.GetValueOrDefault(id) : null;

                return new TopicMaterialItem(
                    material.Id,
                    material.TopicId,
                    material.Kind,
                    material.Title,
                    material.Url,
                    material.Kind == MaterialKind.Video ? VideoLinks.EmbedUrl(material.Url) : null,
                    material.Body,
                    material.DocumentId,
                    document?.FileName,
                    document?.SizeBytes,
                    material.Minutes,
                    material.Position);
            })
        ];
    }
}
