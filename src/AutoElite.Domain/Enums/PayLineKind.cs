namespace AutoElite.Domain.Enums;

/// <summary>What a line of the pay of a staff member is for.</summary>
public enum PayLineKind
{
    /// <summary>Driving lessons that took place.</summary>
    Driving = 1,

    /// <summary>Theory lessons that took place, in academic hours.</summary>
    Theory = 2,

    /// <summary>Driving hours written off for a late cancellation or a no-show; paid by a share of the rate.</summary>
    Burnt = 3,

    /// <summary>The monthly salary.</summary>
    Salary = 4,

    /// <summary>An addition or a deduction entered by an administrator with a reason.</summary>
    Adjustment = 5,

    /// <summary>The difference that lessons corrected after the close of their month make.</summary>
    Correction = 6,

    /// <summary>Internal exams that the staff member conducted.</summary>
    Exam = 7
}
