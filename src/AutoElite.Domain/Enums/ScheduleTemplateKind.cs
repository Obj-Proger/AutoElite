namespace AutoElite.Domain.Enums;

/// <summary>How a payment schedule template spreads the price of a contract.</summary>
public enum ScheduleTemplateKind
{
    /// <summary>In the shares and at the offsets from the start that the template lists.</summary>
    Parts = 1,

    /// <summary>In equal parts every month from the start until the end of training.</summary>
    Monthly = 2
}
