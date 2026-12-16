using AutoElite.Application.AccessLog;
using AutoElite.Application.Common.Pagination;
using AutoElite.Domain.Enums;
using AutoElite.Infrastructure.Persistence;
using AutoElite.Infrastructure.Persistence.Queries;

namespace AutoElite.Infrastructure.AccessLog;

/// <summary>Reads the access log with the names of the staff and of the people whose data it was.</summary>
internal sealed class AccessLogQueries(AutoEliteDbContext dbContext) : IAccessLogQueries
{
    /// <inheritdoc />
    public async Task<PagedList<AccessLogEntry>> GetPageAsync(
        AccessLogFilter filter, PageRequest page, CancellationToken cancellationToken = default)
    {
        var (rows, totalCount) = await Rows(filter).ReadPageAsync(page, cancellationToken);

        return new PagedList<AccessLogEntry>(rows.Select(Entry).ToList(), page, totalCount);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AccessLogEntry>> GetAllAsync(
        AccessLogFilter filter, int limit, CancellationToken cancellationToken = default)
    {
        var rows = await Rows(filter).Take(limit).ToListAsync(cancellationToken);

        return rows.Select(Entry).ToList();
    }

    private IQueryable<Row> Rows(AccessLogFilter filter)
    {
        var records = dbContext.Set<AccessLogRecord>().AsNoTracking();
        if (filter.FromUtc is { } fromUtc)
            records = records.Where(record => record.AtUtc >= fromUtc);

        if (filter.ToUtc is { } toUtc)
            records = records.Where(record => record.AtUtc < toUtc);

        if (filter.UserId is { } userId)
            records = records.Where(record => record.UserId == userId);

        if (filter.SubjectUserId is { } subjectUserId)
            records = records.Where(record => record.SubjectUserId == subjectUserId);

        if (filter.Kind is { } kind)
        {
            var actions = PersonalDataActions.Of(kind);
            records = records.Where(record => actions.Contains(record.Action));
        }

        var users = dbContext.Set<User>().AsNoTracking();
        var leads = dbContext.Set<Lead>().AsNoTracking();

        return records
            .OrderByDescending(record => record.AtUtc)
            .ThenByDescending(record => record.Id)
            .Select(record => new Row
            {
                Id = record.Id,
                AtUtc = record.AtUtc,
                UserId = record.UserId,
                UserLastName = users.Where(user => user.Id == record.UserId).Select(user => user.FullName.LastName).FirstOrDefault(),
                UserFirstName = users.Where(user => user.Id == record.UserId).Select(user => user.FullName.FirstName).FirstOrDefault(),
                UserMiddleName = users.Where(user => user.Id == record.UserId).Select(user => user.FullName.MiddleName).FirstOrDefault(),
                UserRoles = dbContext.Set<UserRoleAssignment>()
                    .Where(assignment => assignment.UserId == record.UserId)
                    .Select(assignment => assignment.Role)
                    .ToList(),
                Action = record.Action,
                Details = record.Details,
                SubjectUserId = record.SubjectUserId,
                SubjectLeadId = record.SubjectLeadId,
                SubjectLastName = users.Where(user => user.Id == record.SubjectUserId).Select(user => user.FullName.LastName).FirstOrDefault(),
                SubjectFirstName = users.Where(user => user.Id == record.SubjectUserId).Select(user => user.FullName.FirstName).FirstOrDefault(),
                SubjectMiddleName = users.Where(user => user.Id == record.SubjectUserId).Select(user => user.FullName.MiddleName).FirstOrDefault(),
                SubjectLeadName = leads.Where(lead => lead.Id == record.SubjectLeadId).Select(lead => lead.ContactName).FirstOrDefault(),
                Address = record.Address,
                DeviceName = record.DeviceName
            });
    }

    private static AccessLogEntry Entry(Row row) => new(
        row.Id,
        row.AtUtc,
        row.UserId,
        ShortName(row.UserLastName, row.UserFirstName, row.UserMiddleName),
        row.UserRoles.Order().ToList(),
        row.Action,
        row.Details,
        row.SubjectUserId,
        row.SubjectLeadId,
        PersonNames.Format(row.SubjectLastName, row.SubjectFirstName, row.SubjectMiddleName) ?? row.SubjectLeadName,
        row.Address,
        row.DeviceName);

    /// <summary>Writes a name as «Петрова А. В.»: the last name and the initials.</summary>
    private static string ShortName(string? lastName, string? firstName, string? middleName)
    {
        if (lastName is null)
            return string.Empty;

        var initials = string.Concat(new[] { firstName, middleName }
            .Where(part => !string.IsNullOrEmpty(part))
            .Select(part => $" {part![0]}."));

        return lastName + initials;
    }

    private sealed class Row
    {
        public Guid Id { get; init; }

        public DateTime AtUtc { get; init; }

        public Guid UserId { get; init; }

        public string? UserLastName { get; init; }

        public string? UserFirstName { get; init; }

        public string? UserMiddleName { get; init; }

        public List<UserRole> UserRoles { get; init; } = [];

        public PersonalDataAction Action { get; init; }

        public string? Details { get; init; }

        public Guid? SubjectUserId { get; init; }

        public Guid? SubjectLeadId { get; init; }

        public string? SubjectLastName { get; init; }

        public string? SubjectFirstName { get; init; }

        public string? SubjectMiddleName { get; init; }

        public string? SubjectLeadName { get; init; }

        public string? Address { get; init; }

        public string? DeviceName { get; init; }
    }
}
