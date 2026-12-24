namespace AutoElite.Domain.Enums;

/// <summary>Whose free windows a student may book.</summary>
public enum InstructorChoice
{
    /// <summary>The windows of any instructor; those of the student's own instructor are shown first.</summary>
    OwnFirst = 1,

    /// <summary>Another instructor's windows only while the student's own instructor has none for the next days.</summary>
    OwnUnlessFull = 2,

    /// <summary>Only the windows of the student's own instructor.</summary>
    OwnOnly = 3
}
