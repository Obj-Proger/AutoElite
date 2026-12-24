namespace AutoElite.Domain.Enums;

/// <summary>What happened to a staff task that the people around it are told of.</summary>
public enum StaffTaskChange
{
    /// <summary>Someone wrote a comment.</summary>
    Commented = 1,

    /// <summary>The assignee finished and asks to check the work.</summary>
    SentToReview = 2,

    /// <summary>The check found something to redo, and the task went back to the assignee.</summary>
    Returned = 3,

    /// <summary>The task was completed.</summary>
    Completed = 4
}
