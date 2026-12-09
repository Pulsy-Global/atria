namespace Atria.Common.Models.Options;

public class NetworkDatasetOptions
{
    public int Id { get; set; }

    public string Name { get; set; }

    public string Label { get; set; }

    public bool RequiresDebug { get; set; }

    public int? LegacyFeedTypeId { get; set; }
}
