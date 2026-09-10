namespace FinTrack.Application.Imports;

/// <summary>
/// How to read the sign of the amount column when the file has no explicit type column.
/// Credit card exports list purchases as positive; bank statements list them as negative.
/// </summary>
public enum ImportAmountMode
{
    /// <summary>Positive is an expense, negative is an income. Default, matches card exports.</summary>
    CardStatement = 1,

    /// <summary>Negative is an expense, positive is an income. Matches bank statements.</summary>
    BankStatement = 2,

    /// <summary>Every row without a type column is an expense.</summary>
    AllExpense = 3,

    /// <summary>Every row without a type column is an income.</summary>
    AllIncome = 4
}
