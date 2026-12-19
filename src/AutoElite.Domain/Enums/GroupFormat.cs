namespace AutoElite.Domain.Enums;

/// <summary>How a study group learns the theory.</summary>
public enum GroupFormat
{
    /// <summary>Lessons in a classroom, as a rule.</summary>
    InPerson = 1,

    /// <summary>Lessons over a video call, as a rule.</summary>
    Online = 2,

    /// <summary>No lessons: the students study the materials of every topic on their own and take its test.</summary>
    SelfStudy = 3
}
