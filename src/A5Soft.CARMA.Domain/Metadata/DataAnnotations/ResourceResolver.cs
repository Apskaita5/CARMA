using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Resources;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Resolves the localized texts of resource keys through the resource types an assembly declares
    /// (<see cref="DisplayResourcesAttribute"/>). Resource managers are found once per assembly and cached; the texts
    /// are resolved on every call (the resource managers cache them per culture), so they follow the current UI
    /// culture.
    /// </summary>
    /// <remarks>Used by the metadata, and by the conventions checking the resources
    /// (<c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>). An entry is named <c>{Key}_{Member}</c>
    /// (<see cref="ComposeKey"/>).</remarks>
    public static class ResourceResolver
    {
        /// <summary>
        /// The separator between a key and a member in a resource entry name.
        /// </summary>
        public const string Separator = "_";


        private static readonly ConcurrentDictionary<Assembly, ResourceSources> _cache
            = new ConcurrentDictionary<Assembly, ResourceSources>();


        /// <summary>
        /// Composes a resource entry name of a key and a member.
        /// </summary>
        public static string ComposeKey(string key, string member) => key + Separator + member;

        /// <summary>
        /// Gets the error in the resource configuration of an assembly; null if none.
        /// </summary>
        public static string GetConfigurationError(Assembly assembly)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));
            return Get(assembly).Error;
        }

        /// <summary>
        /// Gets the resource types and managers an assembly declares, in lookup order.
        /// </summary>
        /// <exception cref="InvalidOperationException">the assembly declares no (valid) resource type</exception>
        public static IReadOnlyList<KeyValuePair<Type, ResourceManager>> GetResourceSources(Assembly assembly)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));

            var sources = Get(assembly);
            if (null != sources.Error) throw new InvalidOperationException(sources.Error);
            return sources.Managers;
        }

        /// <summary>
        /// Ensures that an assembly declares (valid) resource types.
        /// </summary>
        /// <exception cref="InvalidOperationException">the assembly declares no (valid) resource type</exception>
        public static void EnsureConfigured(Assembly assembly) => GetResourceSources(assembly);

        /// <summary>
        /// Resolves a member of a key for the current UI culture in the resource types of the assembly (in their
        /// order); null if not found (or empty).
        /// </summary>
        /// <param name="assembly">the assembly that declares the attribute holding the key</param>
        /// <param name="key">the key</param>
        /// <param name="member">the member</param>
        /// <exception cref="InvalidOperationException">the assembly declares no (valid) resource type</exception>
        public static string Resolve(Assembly assembly, string key, string member)
        {
            if (key.IsNullOrWhiteSpace()) return null;
            return Find(GetResourceSources(assembly), ComposeKey(key, member));
        }

        /// <summary>
        /// Gets whether a member of a key is defined for a culture specifically: in the
        /// culture's own (satellite) resources or those of its specific parents, if any; for a culture without satellite
        /// resources (taken as the neutral language) and for the invariant culture, in the neutral resources. Used by the
        /// conventions to find missing translations.
        /// </summary>
        /// <exception cref="InvalidOperationException">the assembly declares no (valid) resource type</exception>
        public static bool IsDefined(Assembly assembly, string key, string member, CultureInfo culture)
        {
            if (null == culture) throw new ArgumentNullException(nameof(culture));
            return IsDefined(GetResourceSources(assembly), ComposeKey(key, member), culture);
        }

        /// <summary>
        /// Gets the names of the entries of a resource manager in its neutral (invariant) resources.
        /// </summary>
        public static IReadOnlyList<string> GetEntryNames(ResourceManager manager)
        {
            if (null == manager) throw new ArgumentNullException(nameof(manager));

            var result = new List<string>();
            var set = manager.GetResourceSet(CultureInfo.InvariantCulture, true, false);
            if (null == set) return result;

            foreach (DictionaryEntry entry in set)
            {
                if (entry.Key is string name && entry.Value is string) result.Add(name);
            }

            return result;
        }


        private static string Find(IReadOnlyList<KeyValuePair<Type, ResourceManager>> sources, string name)
        {
            foreach (var source in sources)
            {
                var value = source.Value.GetString(name);
                if (!value.IsNullOrWhiteSpace()) return value;
            }
            return null;
        }

        private static bool IsDefined(IReadOnlyList<KeyValuePair<Type, ResourceManager>> sources, string name,
            CultureInfo culture)
        {
            foreach (var source in sources)
            {
                // the culture's own (satellite) resources, if any; a culture without them is the neutral language
                var hasSatellite = false;
                if (!culture.Equals(CultureInfo.InvariantCulture))
                {
                    for (var current = culture; null != current && !current.Equals(CultureInfo.InvariantCulture);
                        current = current.Parent)
                    {
                        var set = source.Value.GetResourceSet(current, true, false);
                        if (null == set) continue;

                        hasSatellite = true;
                        if (!set.GetString(name).IsNullOrWhiteSpace()) return true;
                    }
                }

                if (hasSatellite) continue;

                var neutral = source.Value.GetResourceSet(CultureInfo.InvariantCulture, true, false);
                if (!(neutral?.GetString(name)).IsNullOrWhiteSpace()) return true;
            }
            return false;
        }

        private static ResourceSources Get(Assembly assembly) => _cache.GetOrAdd(assembly, Create);

        private static ResourceSources Create(Assembly assembly)
        {
            var declarations = assembly.GetCustomAttributes<DisplayResourcesAttribute>()
                .Select((a, i) => (Attribute: a, Index: i))
                .OrderBy(d => d.Attribute.Order).ThenBy(d => d.Index)
                .Select(d => d.Attribute)
                .ToList();

            if (declarations.Count < 1) return new ResourceSources(null,
                $"Assembly {assembly.GetName().Name} declares display texts by resource keys, but no resources: " +
                "add [assembly: DisplayResources(typeof(...))].");

            var managers = new List<KeyValuePair<Type, ResourceManager>>();
            foreach (var declaration in declarations)
            {
                var property = declaration.ResourceType
                    .GetProperties(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .FirstOrDefault(p => p.PropertyType == typeof(ResourceManager) && null != p.GetGetMethod(true));

                if (null == property) return new ResourceSources(null,
                    $"Resource type {declaration.ResourceType.FullName} declared by assembly " +
                    $"{assembly.GetName().Name} has no static ResourceManager property.");

                if (!(property.GetValue(null, null) is ResourceManager manager)) return new ResourceSources(null,
                    $"Resource type {declaration.ResourceType.FullName} declared by assembly " +
                    $"{assembly.GetName().Name} returns no ResourceManager.");

                managers.Add(new KeyValuePair<Type, ResourceManager>(declaration.ResourceType, manager));
            }

            return new ResourceSources(managers, null);
        }


        private sealed class ResourceSources
        {
            public ResourceSources(IReadOnlyList<KeyValuePair<Type, ResourceManager>> managers, string error)
            {
                Managers = managers ?? Array.Empty<KeyValuePair<Type, ResourceManager>>();
                Error = error;
            }

            public IReadOnlyList<KeyValuePair<Type, ResourceManager>> Managers { get; }

            public string Error { get; }
        }
    }
}
