namespace AutoElite.Application.Staff;

/// <summary>A car a driving instructor looks after.</summary>
/// <param name="Id">The identifier of the car.</param>
/// <param name="Name">The make and the model.</param>
/// <param name="Plate">The licence plate.</param>
public sealed record InstructorVehicle(Guid Id, string Name, string Plate);

/// <summary>What a student wrote about a lesson.</summary>
/// <param name="StudentName">The full name of the student.</param>
/// <param name="StartUtc">When the lesson started.</param>
/// <param name="Rating">The rating, from 1 to 5.</param>
/// <param name="Comment">The words.</param>
public sealed record LessonReview(string StudentName, DateTime StartUtc, int Rating, string Comment);

/// <summary>How the students rate the lessons of an instructor.</summary>
/// <param name="Average">The average of all ratings, if there are any.</param>
/// <param name="Count">How many lessons were rated.</param>
/// <param name="RecentAverage">The average of the last thirty days, if there are ratings in them.</param>
/// <param name="Reviews">The latest ratings with words, the newest first.</param>
public sealed record InstructorRatings(decimal? Average, int Count, decimal? RecentAverage, IReadOnlyList<LessonReview> Reviews);

/// <summary>What the page of a driving instructor shows besides the contacts and the papers.</summary>
/// <param name="Vehicles">The cars they look after.</param>
/// <param name="Students">How many students who learn now chose them as their instructor.</param>
/// <param name="Ratings">The ratings; <see langword="null"/> for anyone but an administrator.</param>
public sealed record InstructorWork(IReadOnlyList<InstructorVehicle> Vehicles, int Students, InstructorRatings? Ratings);

/// <summary>Reads the cars, the students and, for an administrator, the ratings of a driving instructor.</summary>
/// <param name="UserId">The instructor; the instructors read only their own.</param>
[RequireRoles(UserRole.Administrator, UserRole.DrivingInstructor)]
public sealed record GetInstructorWorkQuery(Guid UserId) : IQuery<InstructorWork>;

/// <summary>Handles <see cref="GetInstructorWorkQuery"/>.</summary>
internal sealed class GetInstructorWorkQueryHandler(StaffAccess access, IStaffQueries queries, TimeProvider timeProvider)
    : IQueryHandler<GetInstructorWorkQuery, InstructorWork>
{
    // How many days back the recent average looks, and how many reviews the page shows.
    private const int RecentDays = 30;
    private const int ReviewCount = 5;

    /// <inheritdoc />
    public async Task<Result<InstructorWork>> Handle(GetInstructorWorkQuery query, CancellationToken cancellationToken)
    {
        var userResult = await access.LoadAsync(query.UserId, cancellationToken);
        if (userResult.IsFailure)
            return Result.Failure<InstructorWork>(userResult.Error);

        var work = await queries.GetInstructorWorkAsync(
            query.UserId, timeProvider.GetUtcNow().UtcDateTime.AddDays(-RecentDays), ReviewCount, cancellationToken);

        // The instructors do not see how they are rated: a student would not write it otherwise.
        return access.MayManage ? work : work with { Ratings = null };
    }
}
