namespace Atria.Common.OData;

public interface IODataValueFilter
{
    string? MapTo { get; }

    Type TranslatorType { get; }
}
