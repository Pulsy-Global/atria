using Atria.Common.OData;

namespace Atria.Common.NetworkFamilies.OData;

[AttributeUsage(AttributeTargets.Property)]
public sealed class ODataDatasetFilterAttribute : Attribute, IODataValueFilter
{
    public ODataDatasetFilterAttribute(string? mapToField = null)
    {
        MapTo = mapToField;
    }

    public string? MapTo { get; }

    public Type TranslatorType => typeof(DatasetValueTranslator);
}
