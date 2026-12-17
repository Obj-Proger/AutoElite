namespace AutoElite.Domain.Enums;

/// <summary>The kind of a document that proves who a person is.</summary>
public enum IdentityDocumentKind
{
    /// <summary>The national passport of the person's country.</summary>
    Passport = 1,

    /// <summary>A passport for travel abroad, or the passport of a foreign citizen.</summary>
    ForeignPassport = 2,

    /// <summary>A residence permit.</summary>
    ResidencePermit = 3,

    /// <summary>A birth certificate, for a child without a passport.</summary>
    BirthCertificate = 4,

    /// <summary>Another document.</summary>
    Other = 5
}
