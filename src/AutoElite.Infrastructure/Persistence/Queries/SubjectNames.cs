using AutoElite.Domain.Enums;

namespace AutoElite.Infrastructure.Persistence.Queries;

/// <summary>
/// Reads the names of the records that others are about, one query for each kind on the page. The kinds that have a name
/// people know are a person, a contract, a vehicle, a group and a lead; the others have none.
/// </summary>
internal static class SubjectNames
{
    /// <summary>Reads the names.</summary>
    /// <param name="dbContext">The database.</param>
    /// <param name="subjects">The records; <see langword="null"/> for a row about nothing.</param>
    /// <param name="cancellationToken">A token that signals cancellation of the operation.</param>
    /// <returns>The names of the records that have one.</returns>
    public static async Task<IReadOnlyDictionary<EntityReference, string>> ReadAsync(
        AutoEliteDbContext dbContext, IEnumerable<EntityReference?> subjects, CancellationToken cancellationToken)
    {
        var names = new Dictionary<EntityReference, string>();
        foreach (var group in subjects.OfType<EntityReference>().Distinct().GroupBy(subject => subject.Kind))
        {
            var ids = group.Select(subject => subject.Id).ToList();
            foreach (var (id, name) in await OfKindAsync(dbContext, group.Key, ids, cancellationToken))
                names[EntityReference.Create(group.Key, id).Value] = name;
        }

        return names;
    }

    private static async Task<Dictionary<Guid, string>> OfKindAsync(
        AutoEliteDbContext dbContext, EntityKind kind, List<Guid> ids, CancellationToken cancellationToken)
    {
        switch (kind)
        {
            case EntityKind.User:
                return await dbContext.Set<User>().AsNoTracking()
                    .Where(user => ids.Contains(user.Id))
                    .ToDictionaryAsync(user => user.Id, user => user.FullName.ToString(), cancellationToken);

            case EntityKind.Contract:
                var contracts = await (
                    from contract in dbContext.Set<Contract>().AsNoTracking()
                    join student in dbContext.Set<User>() on contract.StudentId equals student.Id
                    where ids.Contains(contract.Id)
                    select new { contract.Id, student.FullName.LastName, student.FullName.FirstName, student.FullName.MiddleName })
                    .ToListAsync(cancellationToken);

                return contracts.ToDictionary(
                    row => row.Id, row => PersonNames.Format(row.LastName, row.FirstName, row.MiddleName)!);

            case EntityKind.Vehicle:
                var vehicles = await dbContext.Set<Vehicle>().AsNoTracking()
                    .Where(vehicle => ids.Contains(vehicle.Id))
                    .Select(vehicle => new { vehicle.Id, vehicle.Make, vehicle.Model, vehicle.Plate })
                    .ToListAsync(cancellationToken);

                return vehicles.ToDictionary(
                    row => row.Id,
                    row => row.Model is null ? $"{row.Make}, {row.Plate.Value}" : $"{row.Make} {row.Model}, {row.Plate.Value}");

            case EntityKind.StudyGroup:
                return await dbContext.Set<StudyGroup>().AsNoTracking()
                    .Where(group => ids.Contains(group.Id))
                    .ToDictionaryAsync(group => group.Id, group => group.Name, cancellationToken);

            case EntityKind.Lead:
                return await dbContext.Set<Lead>().AsNoTracking()
                    .Where(lead => ids.Contains(lead.Id))
                    .ToDictionaryAsync(lead => lead.Id, lead => lead.ContactName, cancellationToken);

            default:
                return [];
        }
    }
}
