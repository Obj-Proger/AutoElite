namespace AutoElite.Domain.Enums;

/// <summary>Where a student stands on a topic of the course.</summary>
public enum TopicState
{
    /// <summary>The group has not reached the topic yet.</summary>
    Ahead = 1,

    /// <summary>The group is going through the topic, and the student missed none of its hours so far.</summary>
    InProgress = 2,

    /// <summary>The student attended every hour of the topic.</summary>
    Attended = 3,

    /// <summary>The student missed hours of the topic, and they were counted another way.</summary>
    Credited = 4,

    /// <summary>The student missed hours of the topic that the group went through, and they are not counted yet.</summary>
    Missed = 5
}
