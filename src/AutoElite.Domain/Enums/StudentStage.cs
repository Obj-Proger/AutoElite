namespace AutoElite.Domain.Enums;

/// <summary>
/// Where a student is on the way from the contract to the driving licence. The stages follow one another; a stage is
/// reached when its facts hold, and the stage goes back if a fact is corrected.
/// </summary>
public enum StudentStage
{
    /// <summary>The student is learning and is not yet admitted to the internal exam.</summary>
    Learning = 1,

    /// <summary>The student meets the school's conditions, or was admitted by hand, and may take the internal exam.</summary>
    Admitted = 2,

    /// <summary>The student has taken a part of the internal exam but has not yet passed both parts.</summary>
    InternalExam = 3,

    /// <summary>The student has passed both the theory and the driving parts of the internal exam.</summary>
    InternalExamPassed = 4,

    /// <summary>The school has issued the certificate of completed training.</summary>
    Certified = 5,

    /// <summary>The student takes the exam in the traffic police.</summary>
    StateExam = 6,

    /// <summary>The student has passed both parts of the exam in the traffic police.</summary>
    Licensed = 7,

    /// <summary>The contract was terminated before the end of training.</summary>
    Terminated = 8
}
