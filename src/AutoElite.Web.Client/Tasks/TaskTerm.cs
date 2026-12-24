namespace AutoElite.Web.Tasks;

/// <summary>When a task falls due, which is how the list of tasks is divided.</summary>
public enum TaskTerm
{
    /// <summary>The term has passed.</summary>
    Overdue,

    /// <summary>It is due today.</summary>
    Today,

    /// <summary>It is due by the end of this week.</summary>
    ThisWeek,

    /// <summary>It is due after this week.</summary>
    Later
}
