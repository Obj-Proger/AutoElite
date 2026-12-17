namespace AutoElite.Domain.Enums;

/// <summary>The VAT rate of the school's services, which a receipt under Federal Law 54-FZ states.</summary>
public enum VatRate
{
    /// <summary>The services are not subject to VAT, as the education services of non-profit organizations.</summary>
    None = 1,

    /// <summary>VAT at 0%.</summary>
    Zero = 2,

    /// <summary>VAT at 5%, for schools on the simplified tax system.</summary>
    Five = 3,

    /// <summary>VAT at 7%, for schools on the simplified tax system.</summary>
    Seven = 4,

    /// <summary>VAT at 10%.</summary>
    Ten = 5,

    /// <summary>VAT at 22%, the general rate from 2026.</summary>
    TwentyTwo = 6
}
