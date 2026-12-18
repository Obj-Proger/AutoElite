using System.Globalization;
using System.Text.Json;
using Microsoft.Kiota.Abstractions.Serialization;

namespace AutoElite.Client.Api.Models;

/// <summary>
/// The number of contracts at a stage. The API gives them as an object keyed by the name of the stage, which Kiota keeps
/// as additional data of an empty model, its numbers in whichever type the parser chose.
/// </summary>
public partial class ContractStageCounts
{
    /// <summary>Gives how many contracts are at a stage.</summary>
    /// <param name="stage">The stage.</param>
    /// <returns>The number, or 0 when the API gave none.</returns>
    public int CountOf(StudentStage stage)
    {
        var data = ByStage?.AdditionalData;
        if (data is null)
            return 0;

        var value = data.FirstOrDefault(pair => string.Equals(pair.Key, stage.ToString(), StringComparison.OrdinalIgnoreCase)).Value;
        return value switch
        {
            null => 0,
            int number => number,
            long number => (int)number,
            decimal number => (int)number,
            double number => (int)number,
            UntypedInteger number => number.GetValue(),
            UntypedLong number => (int)number.GetValue(),
            UntypedDecimal number => (int)number.GetValue(),
            UntypedDouble number => (int)number.GetValue(),
            JsonElement { ValueKind: JsonValueKind.Number } element => element.GetInt32(),
            _ => int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 0
        };
    }
}
