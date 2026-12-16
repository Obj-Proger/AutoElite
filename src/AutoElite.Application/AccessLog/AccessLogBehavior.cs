using System.Reflection;

namespace AutoElite.Application.AccessLog;

/// <summary>
/// Records a request marked with <see cref="PersonalDataAccessAttribute"/> in the access log once it succeeds for a
/// person. It runs outside the unit of work, so a recorded change is already saved, and the record is saved on its own.
/// </summary>
internal sealed class AccessLogBehavior<TRequest, TResponse>(IAccessLog accessLog, ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    // Read once per request type, because each closed generic type has its own static field.
    private static readonly PersonalDataAccessAttribute? _access = typeof(TRequest).GetCustomAttribute<PersonalDataAccessAttribute>();
    private static readonly PropertyInfo? _recordProperty = RecordPropertyOf(_access);

    /// <inheritdoc />
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var response = await next();
        if (_access is null || currentUser.IsSystem || currentUser.UserId is null || response is not Result { IsSuccess: true })
            return response;

        var recordId = (Guid?)_recordProperty?.GetValue(request);
        var details = (request as IPersonalDataAccessDetails)?.AccessDetails;
        await accessLog.RecordAsync(_access.Action, recordId, details, cancellationToken);

        return response;
    }

    private static PropertyInfo? RecordPropertyOf(PersonalDataAccessAttribute? access)
    {
        if (access?.RecordProperty is not { } name)
            return null;

        var property = typeof(TRequest).GetProperty(name)
            ?? throw new InvalidOperationException($"{typeof(TRequest).Name} has no property {name} for the access log.");

        return property.PropertyType == typeof(Guid) || property.PropertyType == typeof(Guid?)
            ? property
            : throw new InvalidOperationException($"{typeof(TRequest).Name}.{name} is not a Guid.");
    }
}
