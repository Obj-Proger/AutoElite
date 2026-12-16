using AutoElite.Application.AccessLog;
using AutoElite.Application.Common.Abstractions;
using AutoElite.Domain.Enums;

namespace AutoElite.Application.Tests.AccessLog;

public class AccessLogBehaviorTests
{
    private readonly FakeAccessLog _log = new();

    private Task<Result<int>> Handle<TRequest>(TRequest request, ICurrentUser caller, Result<int>? response = null)
        where TRequest : IRequest<Result<int>> =>
        new AccessLogBehavior<TRequest, Result<int>>(_log, caller)
            .Handle(request, () => Task.FromResult(response ?? Result.Success(1)), CancellationToken.None);

    [Fact]
    public async Task Handle_SuccessfulAccessOfAUser_RecordsTheActionAndTheRecord()
    {
        var studentId = Guid.CreateVersion7();

        await Handle(new CardLikeQuery(studentId), FakeCurrentUser.SignedIn(UserRole.Manager));

        _log.Records.Should().Equal((PersonalDataAction.ViewStudentCard, (Guid?)studentId, (string?)null));
    }

    [Fact]
    public async Task Handle_RequestWithDetails_RecordsThem()
    {
        await Handle(new ExportLikeQuery("Payments.Xlsx"), FakeCurrentUser.SignedIn(UserRole.Manager));

        _log.Records.Should().Equal((PersonalDataAction.ExportReport, (Guid?)null, (string?)"Payments.Xlsx"));
    }

    [Fact]
    public async Task Handle_FailedRequest_RecordsNothing()
    {
        await Handle(
            new CardLikeQuery(Guid.CreateVersion7()),
            FakeCurrentUser.SignedIn(UserRole.Manager),
            Result.Failure<int>(ApplicationErrors.Auth.Forbidden));

        _log.Records.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_TheSystem_RecordsNothing()
    {
        await Handle(new CardLikeQuery(Guid.CreateVersion7()), FakeCurrentUser.System());

        _log.Records.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_UnmarkedRequest_RecordsNothing()
    {
        await Handle(new PlainQuery(), FakeCurrentUser.SignedIn(UserRole.Manager));

        _log.Records.Should().BeEmpty();
    }

    [Fact]
    public void ApplicationRequests_NameAGuidRecordProperty()
    {
        var marked = typeof(PersonalDataAccessAttribute).Assembly.GetTypes()
            .Select(type => (Type: type, Access: type.GetCustomAttributes(typeof(PersonalDataAccessAttribute), false)
                .Cast<PersonalDataAccessAttribute>().SingleOrDefault()))
            .Where(pair => pair.Access is not null)
            .ToList();

        marked.Should().HaveCountGreaterThanOrEqualTo(9);
        foreach (var (type, access) in marked)
        {
            if (access!.RecordProperty is not { } name)
                continue;

            type.GetProperty(name)?.PropertyType.Should().Match(
                propertyType => propertyType == typeof(Guid) || propertyType == typeof(Guid?),
                $"{type.Name}.{name} names the record in the access log");
        }
    }

    [PersonalDataAccess(PersonalDataAction.ViewStudentCard, RecordProperty = nameof(StudentId))]
    private sealed record CardLikeQuery(Guid StudentId) : IQuery<int>;

    [PersonalDataAccess(PersonalDataAction.ExportReport)]
    private sealed record ExportLikeQuery(string AccessDetails) : IQuery<int>, IPersonalDataAccessDetails;

    private sealed record PlainQuery : IQuery<int>;
}
