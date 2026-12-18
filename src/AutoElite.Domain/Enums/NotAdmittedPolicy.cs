namespace AutoElite.Domain.Enums;

/// <summary>What happens when a student who is not admitted comes to the internal exam.</summary>
public enum NotAdmittedPolicy
{
    /// <summary>The student cannot take the exam until admitted by hand.</summary>
    Block = 1,

    /// <summary>The student may take the exam; the staff see a warning.</summary>
    Warn = 2
}
