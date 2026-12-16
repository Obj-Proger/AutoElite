namespace AutoElite.Application.Common.Authorization;

/// <summary>
/// The branches whose records the current user may see: the work zone of a manager. A manager works in one branch,
/// in several or in all of them, as an administrator sets; administrators and users not tied to a branch see the whole
/// school.
/// </summary>
/// <remarks>
/// Records not tied to any branch belong to the school as a whole and are visible in every scope.
/// A record outside the scope is reported as not found, so that its existence is not revealed.
/// Ownership ("my lessons", "my groups") is a separate check made by the handler.
/// </remarks>
public sealed class DataScope : IEquatable<DataScope>
{
    private static readonly IReadOnlySet<Guid> _noBranches = new HashSet<Guid>();

    private DataScope(Guid? homeBranchId, IReadOnlySet<Guid> branchIds)
    {
        HomeBranchId = homeBranchId;
        BranchIds = branchIds;
    }

    /// <summary>Gets a scope that covers every branch.</summary>
    public static DataScope SchoolWide { get; } = new(null, _noBranches);

    /// <summary>
    /// Gets the branch the user belongs to, which new records the user creates are tied to when no other branch is
    /// given; <see langword="null"/> for a user of the whole school without a branch of their own.
    /// </summary>
    public Guid? HomeBranchId { get; }

    /// <summary>Gets the branches the scope is limited to; empty for the whole school.</summary>
    public IReadOnlySet<Guid> BranchIds { get; }

    /// <summary>Gets a value indicating whether the scope covers every branch.</summary>
    public bool IsSchoolWide => BranchIds.Count == 0;

    /// <summary>Creates a scope limited to one branch.</summary>
    /// <param name="branchId">The identifier of the branch.</param>
    public static DataScope ForBranch(Guid branchId) => ForBranches(branchId, []);

    /// <summary>Creates a scope limited to the home branch of a user and the other branches of their work zone.</summary>
    /// <param name="homeBranchId">The branch the user belongs to.</param>
    /// <param name="otherBranchIds">The other branches of the zone; the home branch among them is ignored.</param>
    public static DataScope ForBranches(Guid homeBranchId, IEnumerable<Guid> otherBranchIds)
    {
        ArgumentNullException.ThrowIfNull(otherBranchIds);
        if (homeBranchId == Guid.Empty)
            throw new ArgumentException("The branch identifier must not be empty.", nameof(homeBranchId));

        var branchIds = new HashSet<Guid> { homeBranchId };
        foreach (var branchId in otherBranchIds)
        {
            if (branchId == Guid.Empty)
                throw new ArgumentException("A branch identifier must not be empty.", nameof(otherBranchIds));

            branchIds.Add(branchId);
        }

        return new DataScope(homeBranchId, branchIds);
    }

    /// <summary>Creates a scope of the whole school for a user who belongs to a branch.</summary>
    /// <param name="homeBranchId">The branch the user belongs to, or <see langword="null"/> for none.</param>
    public static DataScope SchoolWideFrom(Guid? homeBranchId) =>
        homeBranchId is null ? SchoolWide : new DataScope(homeBranchId, _noBranches);

    /// <summary>Determines the scope of a user.</summary>
    /// <param name="currentUser">The user on whose behalf the request runs.</param>
    public static DataScope For(ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        if (currentUser.IsInRole(UserRole.Administrator) || currentUser.BranchId is not { } branchId)
            return SchoolWide;

        if (currentUser.WorksInAllBranches)
            return SchoolWideFrom(branchId);

        return ForBranches(branchId, currentUser.ZoneBranchIds);
    }

    /// <summary>Determines whether a record tied to the given branch is inside the scope.</summary>
    /// <param name="recordBranchId">The branch of the record, or <see langword="null"/> if it is not tied to one.</param>
    public bool Includes(Guid? recordBranchId) =>
        IsSchoolWide || recordBranchId is null || BranchIds.Contains(recordBranchId.Value);

    /// <inheritdoc />
    public bool Equals(DataScope? other) =>
        other is not null && HomeBranchId == other.HomeBranchId && BranchIds.SetEquals(other.BranchIds);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as DataScope);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(HomeBranchId, BranchIds.Count);
}
