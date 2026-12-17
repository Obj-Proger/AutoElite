namespace AutoElite.Domain.Enums;

/// <summary>Who a customer or a representative is to the student.</summary>
public enum PersonRelation
{
    /// <summary>The mother; a legal representative of a minor.</summary>
    Mother = 1,

    /// <summary>The father; a legal representative of a minor.</summary>
    Father = 2,

    /// <summary>An adoptive parent; a legal representative of a minor.</summary>
    AdoptiveParent = 3,

    /// <summary>A guardian of a child under 14; a legal representative.</summary>
    Guardian = 4,

    /// <summary>A trustee of a minor from 14 to 18; a legal representative.</summary>
    Trustee = 5,

    /// <summary>The spouse.</summary>
    Spouse = 6,

    /// <summary>Another relative.</summary>
    Relative = 7,

    /// <summary>Someone else.</summary>
    Other = 8
}
