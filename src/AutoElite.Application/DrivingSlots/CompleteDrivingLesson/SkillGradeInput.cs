namespace AutoElite.Application.DrivingSlots.CompleteDrivingLesson;

/// <summary>A grade of one driving skill.</summary>
/// <param name="SkillId">The skill of the school's catalogue.</param>
/// <param name="Grade">The grade, from 1 to 5.</param>
public sealed record SkillGradeInput(Guid SkillId, int Grade);
