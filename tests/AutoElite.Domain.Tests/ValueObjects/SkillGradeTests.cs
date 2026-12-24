namespace AutoElite.Domain.Tests.ValueObjects;

public class SkillGradeTests
{
    private static readonly Guid _skillId = BuiltInListItems.Manoeuvring.Id;

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Create_GradeWithinRange_ReturnsGrade(int grade)
    {
        var result = SkillGrade.Create(_skillId, grade);

        result.IsSuccess.Should().BeTrue();
        result.Value.SkillId.Should().Be(_skillId);
        result.Value.Grade.Should().Be(grade);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Create_GradeOutOfRange_ReturnsGradeOutOfRangeError(int grade)
    {
        var result = SkillGrade.Create(_skillId, grade);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(DomainErrors.SkillGrade.GradeOutOfRange);
    }

    [Fact]
    public void Create_EmptySkill_ReturnsSkillIdEmptyError()
    {
        var result = SkillGrade.Create(Guid.Empty, 4);

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Be(DomainErrors.SkillGrade.SkillIdEmpty);
    }

    [Fact]
    public void ToString_ReturnsSkillAndGrade()
    {
        SkillGrade.Create(_skillId, 4).Value.ToString().Should().Be($"{_skillId}: 4");
    }
}
