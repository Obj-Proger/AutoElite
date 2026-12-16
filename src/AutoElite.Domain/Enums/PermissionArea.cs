namespace AutoElite.Domain.Enums;

/// <summary>The area of work a <see cref="Permission"/> belongs to, by which the permission settings are grouped.</summary>
public enum PermissionArea
{
    /// <summary>Students and their training records.</summary>
    Students = 1,

    /// <summary>Contracts with students.</summary>
    Contracts = 2,

    /// <summary>Payments under contracts.</summary>
    Payments = 3,

    /// <summary>Driving lessons and study groups.</summary>
    Schedule = 4,

    /// <summary>User accounts.</summary>
    Users = 5,

    /// <summary>Reports and their export.</summary>
    Reports = 6
}
