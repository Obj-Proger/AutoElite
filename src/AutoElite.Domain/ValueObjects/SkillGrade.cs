using System.Globalization;

namespace AutoElite.Domain.ValueObjects;

/// <summary>
/// The grade an instructor gave for one driving skill, from 1 (poor) to 5 (excellent). The skills are the school's own
/// list, <see cref="Enums.SchoolList.DrivingSkills"/>.
/// </summary>
public sealed class SkillGrade : ValueObject
{
    /// <summary>The lowest grade.</summary>
    public const int MinGrade = 1;

    /// <summary>The highest grade.</summary>
    public const int MaxGrade = 5;

    /// <summary>Gets the identifier of the graded skill in the school's list.</summary>
    public Guid SkillId { get; }

    /// <summary>Gets the grade.</summary>
    public int Grade { get; }

    private SkillGrade(Guid skillId, int grade)
    {
        SkillId = skillId;
        Grade = grade;
    }

    /// <summary>Validates and creates a skill grade.</summary>
    /// <param name="skillId">The skill; that it is in the school's list is up to the caller.</param>
    /// <param name="grade">The grade, from <see cref="MinGrade"/> to <see cref="MaxGrade"/>.</param>
    /// <returns>The grade, or a failure if the skill is empty or the grade is out of range.</returns>
    public static Result<SkillGrade> Create(Guid skillId, int grade)
    {
        if (skillId == Guid.Empty)
            return Result.Failure<SkillGrade>(DomainErrors.SkillGrade.SkillIdEmpty);

        if (grade is < MinGrade or > MaxGrade)
            return Result.Failure<SkillGrade>(DomainErrors.SkillGrade.GradeOutOfRange);

        return new SkillGrade(skillId, grade);
    }

    /// <inheritdoc />
    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return SkillId;
        yield return Grade;
    }

    /// <inheritdoc />
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{SkillId}: {Grade}");
}
