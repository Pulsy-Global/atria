namespace Atria.Common.NetworkFamilies.Models;

public sealed record NetworkDataset(
    string FamilyKey,
    string Key,
    int Id,
    string Name,
    string Label,
    bool RequiresDebug,
    int? AliasId = null);
