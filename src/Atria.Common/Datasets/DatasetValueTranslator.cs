using Atria.Common.OData;

namespace Atria.Common.Datasets;

public sealed class DatasetValueTranslator(INetworkDatasetRegistry datasets)
    : IODataValueTranslator
{
    public string Translate(string literal)
        => datasets.IdOf(literal).ToString();
}
