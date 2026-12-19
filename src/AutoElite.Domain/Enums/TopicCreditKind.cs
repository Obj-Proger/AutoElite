namespace AutoElite.Domain.Enums;

/// <summary>How a topic that a student missed was counted for them.</summary>
public enum TopicCreditKind
{
    /// <summary>The student studied the materials on their own and passed the test of the topic.</summary>
    SelfStudy = 1,

    /// <summary>An instructor or a manager marked the topic made up with the student.</summary>
    Individual = 2
}
