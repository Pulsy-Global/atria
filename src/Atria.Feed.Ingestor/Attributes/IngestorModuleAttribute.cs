namespace Atria.Feed.Ingestor.Attributes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class IngestorModuleAttribute : Attribute
{
    public IngestorModuleAttribute(string family)
    {
        Family = family;
    }

    public string Family { get; }
}
