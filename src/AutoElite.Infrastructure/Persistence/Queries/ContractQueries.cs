using AutoElite.Application.Common.Authorization;
using AutoElite.Application.Common.Pagination;
using AutoElite.Application.Contracts;
using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>Reads contracts with the names of their student, course and branch, without tracking.</summary>
internal sealed class ContractQueries(AutoEliteDbContext dbContext) : IContractQueries
{
    /// <inheritdoc />
    public async Task<PagedList<ContractListItem>> GetListAsync(
        ContractListFilter filter, DataScope scope, PageRequest page, CancellationToken cancellationToken = default)
    {
        var rows = Filtered(Rows(), filter, scope);
        if (filter.Stage is { } stage)
            rows = rows.Where(row => row.Stage == stage);

        var (found, totalCount) = await Latest(rows).ReadPageAsync(page, cancellationToken);

        return new PagedList<ContractListItem>([.. found.Select(ToListItem)], page, totalCount);
    }

    /// <inheritdoc />
    public async Task<ContractStageCounts> GetStageCountsAsync(
        ContractListFilter filter, DataScope scope, DateOnly medicalCertificateEndsBy, CancellationToken cancellationToken = default)
    {
        var rows = Filtered(Rows(), filter with { Stage = null, MedicalCertificateEndsBy = null }, scope);
        var byStage = await rows
            .GroupBy(row => row.Stage)
            .Select(group => new { Stage = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Stage, group => group.Count, cancellationToken);
        var ending = await rows.CountAsync(
            row => row.Status == ContractStatus.Active
                && row.MedicalCertificateValidUntil != null
                && row.MedicalCertificateValidUntil <= medicalCertificateEndsBy,
            cancellationToken);

        return new ContractStageCounts(byStage.Values.Sum(), byStage, ending);
    }

    private static IQueryable<ContractRow> Filtered(IQueryable<ContractRow> rows, ContractListFilter filter, DataScope scope)
    {
        if (!scope.IsSchoolWide)
            rows = rows.Where(row => row.BranchId == null || scope.BranchIds.Contains(row.BranchId.Value));

        if (QueryExtensions.ContainsPattern(filter.Search) is { } pattern)
        {
            // The email column holds the address as text; the casts let SQL search it although it is a value object.
            rows = rows.Where(row =>
                EF.Functions.ILike(row.Number, pattern, QueryExtensions.LikeEscape)
                || EF.Functions.ILike(row.StudentLastName, pattern, QueryExtensions.LikeEscape)
                || EF.Functions.ILike(row.StudentFirstName, pattern, QueryExtensions.LikeEscape)
                || EF.Functions.ILike(row.StudentMiddleName!, pattern, QueryExtensions.LikeEscape)
                || EF.Functions.ILike((string)(object)row.StudentEmail, pattern, QueryExtensions.LikeEscape));
        }

        if (filter.Status is { } status)
            rows = rows.Where(row => row.Status == status);

        if (filter.CourseId is { } courseId)
            rows = rows.Where(row => row.CourseId == courseId);

        if (filter.BranchId is { } branchId)
            rows = rows.Where(row => row.BranchId == branchId);

        if (filter.StudentId is { } studentId)
            rows = rows.Where(row => row.StudentId == studentId);

        if (filter.CuratorId is { } curatorId)
            rows = rows.Where(row => row.CuratorId == curatorId);

        if (filter.HasDebt is { } hasDebt)
            rows = rows.Where(row => (row.PriceAmount > row.PaidAmount) == hasDebt);

        if (filter.MedicalCertificateEndsBy is { } endsBy)
        {
            rows = rows.Where(row => row.Status == ContractStatus.Active
                && row.MedicalCertificateValidUntil != null
                && row.MedicalCertificateValidUntil <= endsBy);
        }

        return rows;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContractListItem>> GetOfStudentAsync(
        Guid studentId, CancellationToken cancellationToken = default)
    {
        var found = await Latest(Rows().Where(row => row.StudentId == studentId)).ToListAsync(cancellationToken);

        return [.. found.Select(ToListItem)];
    }

    /// <inheritdoc />
    public async Task<ContractDetails?> GetDetailsAsync(Guid contractId, CancellationToken cancellationToken = default)
    {
        var row = await Rows().FirstOrDefaultAsync(found => found.Id == contractId, cancellationToken);

        return row is null
            ? null
            : new ContractDetails(
                row.Id, row.Number, row.StudentId, StudentName(row), row.CourseId, row.CourseName, row.Category,
                row.Transmission, row.BranchId, row.BranchName, row.Status, row.StartDate, row.EndDate, row.ClosedOn,
                row.TerminationReason, row.Currency.Code, row.PriceAmount, row.PaidAmount, row.PriceAmount - row.PaidAmount,
                row.CompletedPracticeHours, row.CoursePracticeHours, row.AttendedTheoryLessons, row.QualityScore,
                row.CreatedAtUtc,
                row.CuratorId is { } curatorId
                    ? new ContractCurator(
                        curatorId, CuratorName(row)!, row.CuratorBranchName, row.CuratorPhone?.Value, row.CuratorAssignedAtUtc)
                    : null);
    }

    /// <inheritdoc />
    public async Task<ContractCurator?> GetStudentCuratorAsync(Guid studentId, CancellationToken cancellationToken = default)
    {
        var row = await Rows()
            .Where(found => found.StudentId == studentId && found.CuratorId != null)
            .OrderByDescending(found => found.Status == ContractStatus.Active)
            .ThenByDescending(found => found.StartDate)
            .ThenByDescending(found => found.Number)
            .FirstOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new ContractCurator(
                row.CuratorId!.Value, CuratorName(row)!, row.CuratorBranchName, row.CuratorPhone?.Value, row.CuratorAssignedAtUtc);
    }

    private static IQueryable<ContractRow> Latest(IQueryable<ContractRow> rows) =>
        rows.OrderByDescending(row => row.StartDate).ThenByDescending(row => row.Number);

    private static ContractListItem ToListItem(ContractRow row) =>
        new(
            row.Id, row.Number, row.StudentId, StudentName(row), row.CourseId, row.CourseName, row.Category,
            row.Transmission, row.BranchId, row.BranchName, row.Status, row.StartDate, row.EndDate, row.Currency.Code,
            row.PriceAmount, row.PaidAmount, row.PriceAmount - row.PaidAmount, row.CuratorId, CuratorName(row), row.Stage,
            row.AdmittedOn, row.CertificateNumber, row.CertificateIssuedOn, row.ClosedOn, row.CompletedPracticeHours,
            row.CoursePracticeHours, row.MedicalCertificateValidUntil, row.StateExamReports);

    private static string? CuratorName(ContractRow row) =>
        PersonNames.Format(row.CuratorLastName, row.CuratorFirstName, row.CuratorMiddleName);

    private static string StudentName(ContractRow row) =>
        PersonNames.Format(row.StudentLastName, row.StudentFirstName, row.StudentMiddleName)!;

    private IQueryable<ContractRow> Rows() =>
        from contract in dbContext.Set<Contract>().AsNoTracking()
        join student in dbContext.Set<User>() on contract.StudentId equals student.Id
        join course in dbContext.Set<Course>() on contract.CourseId equals course.Id
        join branch in dbContext.Set<Branch>() on contract.BranchId equals (Guid?)branch.Id into branches
        from branch in branches.DefaultIfEmpty()
        join curator in dbContext.Set<User>() on contract.CuratorId equals (Guid?)curator.Id into curators
        from curator in curators.DefaultIfEmpty()
        join curatorBranch in dbContext.Set<Branch>() on curator.BranchId equals (Guid?)curatorBranch.Id into curatorBranches
        from curatorBranch in curatorBranches.DefaultIfEmpty()
        select new ContractRow
        {
            Id = contract.Id,
            Number = contract.Number,
            StudentId = contract.StudentId,
            StudentLastName = student.FullName.LastName,
            StudentFirstName = student.FullName.FirstName,
            StudentMiddleName = student.FullName.MiddleName,
            StudentEmail = student.Email,
            CourseId = contract.CourseId,
            CourseName = course.Name,
            CoursePracticeHours = course.PracticeHours,
            Category = contract.Category,
            Transmission = contract.Transmission,
            BranchId = contract.BranchId,
            BranchName = branch == null ? null : branch.Name,
            Status = contract.Status,
            StartDate = contract.StartDate,
            EndDate = contract.EndDate,
            ClosedOn = contract.ClosedOn,
            TerminationReason = contract.TerminationReason,
            Currency = contract.Price.Currency,
            PriceAmount = contract.Price.Amount,
            PaidAmount = contract.PaidAmount.Amount,
            CompletedPracticeHours = contract.CompletedPracticeHours,
            AttendedTheoryLessons = contract.AttendedTheoryLessons,
            QualityScore = contract.QualityScore,
            CreatedAtUtc = contract.CreatedAtUtc,
            CuratorId = contract.CuratorId,
            CuratorLastName = curator == null ? null : curator.FullName.LastName,
            CuratorFirstName = curator == null ? null : curator.FullName.FirstName,
            CuratorMiddleName = curator == null ? null : curator.FullName.MiddleName,
            CuratorPhone = curator == null ? null : curator.Phone,
            CuratorBranchName = curatorBranch == null ? null : curatorBranch.Name,
            CuratorAssignedAtUtc = contract.CuratorAssignedAtUtc,
            Stage = contract.Stage,
            AdmittedOn = contract.AdmittedOn,
            CertificateNumber = contract.CertificateNumber,
            CertificateIssuedOn = contract.CertificateIssuedOn,
            MedicalCertificateValidUntil = student.MedicalCertificate == null ? null : student.MedicalCertificate!.ValidUntil,
            StateExamReports = dbContext.Set<StateExamAttempt>()
                .Count(attempt => attempt.ContractId == contract.Id && attempt.ConfirmedAtUtc == null)
        };

    /// <summary>The columns of a contract that the read models are built from.</summary>
    private sealed class ContractRow
    {
        public Guid Id { get; init; }

        public string Number { get; init; } = null!;

        public Guid StudentId { get; init; }

        public string StudentLastName { get; init; } = null!;

        public string StudentFirstName { get; init; } = null!;

        public string? StudentMiddleName { get; init; }

        public Email StudentEmail { get; init; } = null!;

        public Guid CourseId { get; init; }

        public string CourseName { get; init; } = null!;

        public int CoursePracticeHours { get; init; }

        public LicenseCategory Category { get; init; }

        public Transmission Transmission { get; init; }

        public Guid? BranchId { get; init; }

        public string? BranchName { get; init; }

        public ContractStatus Status { get; init; }

        public DateOnly StartDate { get; init; }

        public DateOnly EndDate { get; init; }

        public DateOnly? ClosedOn { get; init; }

        public string? TerminationReason { get; init; }

        public Currency Currency { get; init; } = null!;

        public decimal PriceAmount { get; init; }

        public decimal PaidAmount { get; init; }

        public decimal CompletedPracticeHours { get; init; }

        public int AttendedTheoryLessons { get; init; }

        public decimal? QualityScore { get; init; }

        public DateTime CreatedAtUtc { get; init; }

        public Guid? CuratorId { get; init; }

        public string? CuratorLastName { get; init; }

        public string? CuratorFirstName { get; init; }

        public StudentStage Stage { get; init; }

        public DateOnly? AdmittedOn { get; init; }

        public string? CertificateNumber { get; init; }

        public DateOnly? CertificateIssuedOn { get; init; }

        public DateOnly? MedicalCertificateValidUntil { get; init; }

        public int StateExamReports { get; init; }

        public string? CuratorMiddleName { get; init; }

        public PhoneNumber? CuratorPhone { get; init; }

        public string? CuratorBranchName { get; init; }

        public DateTime? CuratorAssignedAtUtc { get; init; }
    }
}
