namespace AutoElite.Domain.Enums;

/// <summary>The tax system of the school, which a receipt under Federal Law 54-FZ states.</summary>
public enum TaxSystem
{
    /// <summary>The general tax system (ОСН).</summary>
    General = 1,

    /// <summary>The simplified tax system on income (УСН «доходы»).</summary>
    SimplifiedIncome = 2,

    /// <summary>The simplified tax system on income minus expenses (УСН «доходы минус расходы»).</summary>
    SimplifiedIncomeMinusExpenses = 3,

    /// <summary>The unified agricultural tax (ЕСХН).</summary>
    UnifiedAgricultural = 5,

    /// <summary>The patent tax system (ПСН).</summary>
    Patent = 6
}
