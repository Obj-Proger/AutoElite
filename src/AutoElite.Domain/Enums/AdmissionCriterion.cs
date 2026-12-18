namespace AutoElite.Domain.Enums;

/// <summary>A condition the school sets for admission to the internal exam.</summary>
public enum AdmissionCriterion
{
    /// <summary>The student attended at least the set share of the group's theory lessons.</summary>
    Theory = 1,

    /// <summary>The student drove all the practice hours of the course.</summary>
    PracticeHours = 2,

    /// <summary>No part of the payment schedule is overdue; without a schedule, nothing is owed.</summary>
    Payments = 3,

    /// <summary>The last practice tests were passed.</summary>
    PracticeTests = 4,

    /// <summary>The student has a medical certificate that is valid on the day.</summary>
    MedicalCertificate = 5
}
