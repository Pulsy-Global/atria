namespace Atria.Core.Data.Entities.Enums;

public static class AtriaDataTypeExtensions
{
    public static string ToDatasetId(this AtriaDataType dataType) => dataType switch
    {
        AtriaDataType.BlockWithTransactions => "transactions",
        AtriaDataType.BlockWithLogs => "logs",
        AtriaDataType.BlockWithTraces => "traces",
        _ => throw new ArgumentOutOfRangeException(
            nameof(dataType),
            $"Data type {dataType} has no canonical dataset id"),
    };

    public static bool TryFromDatasetId(string datasetId, out AtriaDataType dataType)
    {
        foreach (AtriaDataType value in Enum.GetValues<AtriaDataType>())
        {
            if (string.Equals(value.ToDatasetId(), datasetId, StringComparison.OrdinalIgnoreCase))
            {
                dataType = value;
                return true;
            }
        }

        dataType = default;
        return false;
    }
}
