using Atria.Common.Models.Options;
using Atria.Contracts.Events.Feed.Enums;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Atria.Common.Datasets;

public static class NetworkDatasetValidation
{
    private static readonly Regex DatasetNamePattern = new(
        "^[a-z0-9][a-z0-9_-]*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static NetworkDataset Validate(string familyKey, string key, NetworkDatasetOptions? options)
    {
        if (!IsValidDeclaration(familyKey, key, options, out var dataset, out var error))
        {
            throw new InvalidOperationException(error);
        }

        return dataset;
    }

    public static void EnsureDistinct(IReadOnlyList<NetworkDataset> declared, NetworkDataset dataset)
    {
        foreach (var other in declared)
        {
            if (!IsValidAddition(other, dataset, out var error))
            {
                throw new InvalidOperationException(error);
            }
        }
    }

    private static bool IsValidDeclaration(
        string familyKey,
        string key,
        NetworkDatasetOptions? options,
        [NotNullWhen(true)] out NetworkDataset? dataset,
        [NotNullWhen(false)] out string? error)
    {
        dataset = null;

        if (string.IsNullOrWhiteSpace(key))
        {
            error = $"Network family '{familyKey}' declares a dataset with an empty key.";
            return false;
        }

        if (options == null)
        {
            error = $"Network family '{familyKey}' declares dataset '{key}' without a declaration body.";
            return false;
        }

        if (options.Id <= 0)
        {
            error = $"Network family '{familyKey}' declares dataset '{key}' without a positive id.";
            return false;
        }

        var name = options.Name?.Trim() ?? string.Empty;

        if (!DatasetNamePattern.IsMatch(name))
        {
            error =
                $"Network family '{familyKey}' declares dataset '{key}' with id '{name}'. A dataset id is a KV key " +
                "prefix and a wire value: lowercase letters, digits, '_' and '-', no dots or separators.";
            return false;
        }

        FeedDataType? legacyFeedType = null;

        if (options.LegacyFeedTypeId.HasValue)
        {
            var legacyId = options.LegacyFeedTypeId.Value;

            if (!Enum.IsDefined((FeedDataType)legacyId))
            {
                error =
                    $"Network family '{familyKey}' declares dataset '{key}' with legacyFeedTypeId {legacyId}, " +
                    $"which is not a {nameof(FeedDataType)} member.";
                return false;
            }

            legacyFeedType = (FeedDataType)legacyId;
        }

        dataset = new NetworkDataset(
            familyKey,
            key.Trim(),
            options.Id,
            name,
            options.Label?.Trim() ?? string.Empty,
            options.RequiresDebug,
            legacyFeedType);

        error = null;
        return true;
    }

    private static bool IsValidAddition(
        NetworkDataset declared,
        NetworkDataset candidate,
        [NotNullWhen(false)] out string? error)
    {
        if (string.Equals(declared.Key, candidate.Key, StringComparison.OrdinalIgnoreCase))
        {
            error =
                $"Dataset key '{candidate.Key}' is declared by network families " +
                $"'{declared.FamilyKey}' and '{candidate.FamilyKey}'.";
            return false;
        }

        if (string.Equals(declared.FamilyKey, candidate.FamilyKey, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(declared.Name, candidate.Name, StringComparison.OrdinalIgnoreCase))
        {
            error =
                $"Network family '{candidate.FamilyKey}' declares the dataset name '{candidate.Name}' " +
                $"for both '{declared.Key}' and '{candidate.Key}'. Names are unique within a family; a " +
                "dataset name is the KV key prefix inside a per-network bucket, so families may share it.";
            return false;
        }

        if (declared.Id == candidate.Id)
        {
            error =
                $"Dataset id {candidate.Id} is used by '{declared.Key}' ('{declared.FamilyKey}') " +
                $"and '{candidate.Key}' ('{candidate.FamilyKey}').";
            return false;
        }

        if (declared.LegacyFeedType.HasValue && declared.LegacyFeedType == candidate.LegacyFeedType)
        {
            error =
                $"Legacy feed type {declared.LegacyFeedType} is claimed by both '{declared.Key}' " +
                $"('{declared.FamilyKey}') and '{candidate.Key}' ('{candidate.FamilyKey}').";
            return false;
        }

        error = null;
        return true;
    }
}
