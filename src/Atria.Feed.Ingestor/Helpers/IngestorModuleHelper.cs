using Atria.Feed.Ingestor.Attributes;
using Atria.Feed.Ingestor.Interfaces;
using System.Reflection;

namespace Atria.Feed.Ingestor.Helpers;

internal static class IngestorModuleHelper
{
    internal static IIngestorModuleDescriptor ResolveDescriptor(string family)
    {
        var candidates = EnumerateModuleCandidates().ToList();

        var matches = candidates
            .Where(c => string.Equals(c.Attribute.Family, family, StringComparison.OrdinalIgnoreCase))
            .ToList();

        switch (matches.Count)
        {
            case 0:
                var known = candidates.Select(c => c.Attribute.Family)
                    .Distinct(StringComparer.OrdinalIgnoreCase);

                throw new NotSupportedException(
                    $"Network family '{family}' is not supported by the Ingestor. " +
                    $"Known families: {string.Join(", ", known)}.");

            case > 1:
                var declaredBy = string.Join(", ", matches.Select(m => m.Type.FullName));

                throw new InvalidOperationException(
                    $"Duplicate network module family '{family}': {declaredBy} all declare it.");

            default:
                return CreateDescriptor(matches[0].Type);
        }
    }

    private static IEnumerable<(Type Type, IngestorModuleAttribute Attribute)> EnumerateModuleCandidates()
    {
        foreach (var type in AppDomain.CurrentDomain.GetAssemblies().SelectMany(GetTypesSafely))
        {
            var attribute = type.GetCustomAttributes(typeof(IngestorModuleAttribute), inherit: false)
                .Cast<IngestorModuleAttribute>()
                .FirstOrDefault();

            if (attribute == null || !typeof(IIngestorModuleDescriptor).IsAssignableFrom(type))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(attribute.Family))
            {
                throw new InvalidOperationException(
                    $"Network module '{type.FullName}' declares [IngestorModule] with an empty family.");
            }

            yield return (type, attribute);
        }
    }

    private static IIngestorModuleDescriptor CreateDescriptor(Type type)
    {
        try
        {
            return Activator.CreateInstance(type) as IIngestorModuleDescriptor
                ?? throw new InvalidOperationException(
                    $"Network module '{type.FullName}' is marked [IngestorModule] but cannot be created as a descriptor.");
        }
        catch (MissingMethodException ex)
        {
            throw new InvalidOperationException(
                $"Network module '{type.FullName}' must have a public parameterless constructor.", ex);
        }
    }

    private static IEnumerable<Type> GetTypesSafely(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t != null).Cast<Type>();
        }
    }
}
