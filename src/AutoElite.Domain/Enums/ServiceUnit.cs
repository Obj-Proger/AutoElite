namespace AutoElite.Domain.Enums;

/// <summary>What one unit of an additional service is, which the price is given for.</summary>
public enum ServiceUnit
{
    /// <summary>An hour, such as an extra hour of driving.</summary>
    Hour = 1,

    /// <summary>An attempt, such as a retake of the internal exam.</summary>
    Attempt = 2,

    /// <summary>An exam, such as renting the car for the exam at the traffic police.</summary>
    Exam = 3,

    /// <summary>The service is provided once.</summary>
    Once = 4
}
