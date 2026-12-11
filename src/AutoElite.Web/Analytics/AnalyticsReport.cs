namespace AutoElite.Web.Analytics;

/// <summary>The reports of the figures of the school, named as the API names them in the address of a report file.</summary>
public enum AnalyticsReport
{
    /// <summary>The leads by source and by status.</summary>
    LeadStatistics,

    /// <summary>The money received and refunded by month.</summary>
    Revenue,

    /// <summary>The contracts by status.</summary>
    ContractSummary,

    /// <summary>The work of the instructors.</summary>
    InstructorWorkload,

    /// <summary>The tasks of the staff.</summary>
    StaffActivity
}
