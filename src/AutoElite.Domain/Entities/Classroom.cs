namespace AutoElite.Domain.Entities;

/// <summary>
/// A classroom of a branch, where groups have their theory lessons. Two lessons may not be in one classroom at once; a
/// group larger than the classroom gets a warning only.
/// </summary>
/// <remarks>Uniqueness of the name within the branch is checked by the application layer.</remarks>
public sealed class Classroom : AuditableEntity
{
    /// <summary>The longest name of a classroom.</summary>
    public const int MaxNameLength = 100;

    /// <summary>The most seats of a classroom.</summary>
    public const int MaxCapacity = 500;

    /// <summary>Gets the branch of the classroom.</summary>
    public Guid BranchId { get; private set; }

    /// <summary>Gets the name of the classroom, unique within the branch.</summary>
    public string Name { get; private set; } = null!;

    /// <summary>Gets how many students the classroom seats.</summary>
    public int Capacity { get; private set; }

    /// <summary>Gets a value indicating whether the classroom is in use; a hidden one is kept for the lessons held in it.</summary>
    public bool IsActive { get; private set; }

    private Classroom(Guid id, Guid branchId, string name, int capacity) : base(id)
    {
        BranchId = branchId;
        Name = name;
        Capacity = capacity;
        IsActive = true;
    }

    /// <summary>Required by EF Core for entity materialization.</summary>
    private Classroom()
    {
    }

    /// <summary>Creates a classroom in use.</summary>
    /// <param name="branchId">The branch of the classroom.</param>
    /// <param name="name">The name of the classroom.</param>
    /// <param name="capacity">How many students it seats.</param>
    /// <returns>The classroom, or the first validation failure.</returns>
    public static Result<Classroom> Create(Guid branchId, string? name, int capacity)
    {
        var branchResult = Guard.NotEmpty(branchId, DomainErrors.Classroom.BranchIdEmpty);
        if (branchResult.IsFailure)
            return Result.Failure<Classroom>(branchResult.Error);

        var valuesResult = Validate(name, capacity);
        if (valuesResult.IsFailure)
            return Result.Failure<Classroom>(valuesResult.Error);

        return new Classroom(Guid.CreateVersion7(), branchId, valuesResult.Value, capacity);
    }

    /// <summary>Renames the classroom and changes its capacity.</summary>
    /// <param name="name">The new name.</param>
    /// <param name="capacity">How many students it seats.</param>
    /// <returns>A failure if a value is not valid.</returns>
    public Result Update(string? name, int capacity)
    {
        var valuesResult = Validate(name, capacity);
        if (valuesResult.IsFailure)
            return Result.Failure(valuesResult.Error);

        Name = valuesResult.Value;
        Capacity = capacity;

        return Result.Success();
    }

    /// <summary>Hides the classroom or puts it back in use.</summary>
    /// <param name="isActive">Whether the classroom is in use.</param>
    public void SetActive(bool isActive) => IsActive = isActive;

    private static Result<string> Validate(string? name, int capacity)
    {
        var nameResult = Guard.RequiredText(name, MaxNameLength, DomainErrors.Classroom.NameEmpty, DomainErrors.Classroom.NameTooLong);
        if (nameResult.IsFailure)
            return nameResult;

        return capacity is < 1 or > MaxCapacity ? Result.Failure<string>(DomainErrors.Classroom.CapacityOutOfRange) : nameResult;
    }
}
