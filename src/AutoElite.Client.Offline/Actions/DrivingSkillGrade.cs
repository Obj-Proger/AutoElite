using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoElite.Client.Offline.Actions;

/// <summary>The grade of one driving skill at a lesson.</summary>
/// <param name="SkillId">The skill, an item of the school's list.</param>
/// <param name="Grade">The grade, from 1 to 5.</param>
[JsonConverter(typeof(DrivingSkillGradeConverter))]
public sealed record DrivingSkillGrade(Guid SkillId, int Grade);

/// <summary>
/// Reads the grades of the queue. An earlier version of the application kept a skill by its name; a lesson recorded then
/// and not sent yet keeps its grades, since the skills of that time are items of the list with fixed identifiers.
/// </summary>
internal sealed class DrivingSkillGradeConverter : JsonConverter<DrivingSkillGrade>
{
    private static readonly string[] _namedSkills =
        ["VehicleControl", "GearShifting", "Manoeuvring", "TrafficRules", "Observation", "CityDriving"];

    /// <inheritdoc />
    public override DrivingSkillGrade Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var grade = document.RootElement.GetProperty("grade").GetInt32();
        if (document.RootElement.TryGetProperty("skillId", out var skillId))
            return new DrivingSkillGrade(skillId.GetGuid(), grade);

        var number = Array.IndexOf(_namedSkills, document.RootElement.GetProperty("skill").GetString()) + 1;

        return number > 0
            ? new DrivingSkillGrade(new Guid($"0193c0de-0003-7000-8000-00000000000{number}"), grade)
            : throw new JsonException("The skill of the grade is unknown.");
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DrivingSkillGrade value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("skillId", value.SkillId);
        writer.WriteNumber("grade", value.Grade);
        writer.WriteEndObject();
    }
}
