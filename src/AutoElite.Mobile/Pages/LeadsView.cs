namespace AutoElite.Mobile.Pages;

/// <summary>Which leads the page of the leads shows.</summary>
public enum LeadsView
{
    /// <summary>The open leads whose next contact is due by the end of today, the overdue first.</summary>
    Today,

    /// <summary>The new leads of the branch scope, which anyone may take on.</summary>
    New,

    /// <summary>The leads in progress: a manager's own, every one for an administrator.</summary>
    InProgress,

    /// <summary>Every lead of the branch scope, in any status.</summary>
    All
}
