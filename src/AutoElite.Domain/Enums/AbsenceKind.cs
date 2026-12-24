namespace AutoElite.Domain.Enums;

/// <summary>Why a member of the staff is away.</summary>
public enum AbsenceKind
{
    /// <summary>A vacation; the school may require an administrator to approve it.</summary>
    Vacation = 1,

    /// <summary>A sick leave; it is in force at once.</summary>
    SickLeave = 2,

    /// <summary>Another reason, such as a training course; approved like a vacation.</summary>
    Other = 3
}
