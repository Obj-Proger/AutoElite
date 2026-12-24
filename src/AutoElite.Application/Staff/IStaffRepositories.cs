namespace AutoElite.Application.Staff;

/// <summary>Loads, adds and removes the papers of the staff.</summary>
public interface IStaffPaperRepository : IRepository<StaffPaper>
{
    /// <summary>Loads the papers of a kind of a staff member.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="kindId">The kind.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StaffPaper>> GetOfKindAsync(Guid userId, Guid kindId, CancellationToken cancellationToken = default);

    /// <summary>Loads the papers that end within a time and have no later one of the same kind.</summary>
    /// <param name="today">The first day of the time.</param>
    /// <param name="endsBy">The last day of the time.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StaffPaper>> GetEndingAsync(DateOnly today, DateOnly endsBy, CancellationToken cancellationToken = default);

    /// <summary>Removes a paper; it is deleted on the next save.</summary>
    /// <param name="paper">The paper.</param>
    void Remove(StaffPaper paper);
}

/// <summary>Loads and adds the absences of the staff.</summary>
public interface IStaffAbsenceRepository : IRepository<StaffAbsence>
{
    /// <summary>Loads the absences of a staff member that wait for a decision or are in force and are not over.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="from">The day from which absences count.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlyList<StaffAbsence>> GetOpenOfUserAsync(Guid userId, DateOnly from, CancellationToken cancellationToken = default);

    /// <summary>Tells whether a staff member has another absence, waiting or in force, on some of the days.</summary>
    /// <param name="userId">The staff member.</param>
    /// <param name="from">The first day.</param>
    /// <param name="until">The last day.</param>
    /// <param name="exceptId">An absence that does not count.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<bool> HasOverlapAsync(
        Guid userId, DateOnly from, DateOnly until, Guid? exceptId, CancellationToken cancellationToken = default);

    /// <summary>Gets which members of the staff are away on a day.</summary>
    /// <param name="day">The day.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    Task<IReadOnlySet<Guid>> GetAwayOnAsync(DateOnly day, CancellationToken cancellationToken = default);
}
