namespace AutoElite.Domain.Enums;

/// <summary>When the students of a group see the study materials of a topic.</summary>
public enum MaterialVisibility
{
    /// <summary>Every topic of the course at once.</summary>
    All = 1,

    /// <summary>A topic once a lesson of the group on it has started, or once the instructor opens it.</summary>
    AfterLesson = 2,

    /// <summary>A topic only once the instructor opens it.</summary>
    ByInstructor = 3
}
