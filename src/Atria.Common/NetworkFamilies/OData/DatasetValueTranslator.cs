using Atria.Common.NetworkFamilies.Registry;
using Atria.Common.OData;

namespace Atria.Common.NetworkFamilies.OData;

public sealed class DatasetValueTranslator(INetworkDatasetRegistry datasets)
    : IODataValueTranslator
{
    public string Translate(string literal)
        => datasets.IdOf(literal).ToString();
}
