using A5Soft.CARMA.Application.UseCases.Entities;
using A5Soft.CARMA.Application.UseCases.Queries;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Reflection;
using System.Collections.Generic;
using System;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions.Rules;
using System.Reflection.Emit;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.ClientCaching"/>: [ClientCacheLifetime] only on lookups and singleton lookups; a singleton
    /// lookup is fetched by a <see cref="SingletonLookupUseCaseBase{TAppContext,TIdentity,TSingleton,TResult}"/>; every
    /// singleton lookup's domain singleton is updated by an <see cref="UpdateSingletonUseCaseBase{TAppContext,TIdentity,TSingleton}"/>,
    /// and every cached lookup's entity is changed by an entity use case base (itself or as a child), which drop the
    /// cached values.
    /// </summary>
    internal sealed class ClientCachingRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.ClientCaching;

        protected override void Check(ApplicationConventionContext context)
        {
            var framework = typeof(QueryResultBase).Assembly;
            var types = context.Types.Where(t => t.IsClass && t.Assembly != framework).ToList();

            foreach (var type in types.Where(t => t.IsDefined(typeof(ClientCacheLifetimeAttribute), false)
                && !t.IsLookup() && !t.IsSingletonLookup()))
                context.Report(this, type, string.Empty, "has [ClientCacheLifetime], but only lookups and singleton " +
                    "lookups (SingletonLookupBase<TSingleton>) are cached on the client: on any other type it means " +
                    "nothing");

            var updated = types
                .Select(t => t.FindGenericBase(typeof(UpdateSingletonUseCaseBase<,,>))?.GetGenericArguments()[2])
                .Where(t => null != t)
                .ToList();

            foreach (var type in types.Where(t => !t.IsAbstract && t.IsSingletonLookup()))
            {
                var singleton = type.GetSingletonLookupSingletonType();
                if (updated.Contains(singleton)) continue;

                context.Report(this, type, null, string.Empty, $"views the domain singleton {singleton.Name}, but no " +
                    $"use case checked updates it through UpdateSingletonUseCaseBase: the cached view is dropped only " +
                    "when it expires, not when the singleton changes", ConventionSeverity.Warning);
            }
            CheckInvalidationOverrides(context, types);
            CheckQueryUseCases(context, types);
            CheckLookupsDropped(context, types);
        }

        // A9: a singleton lookup fetched by a query use case base is neither cached nor dropped with its singleton
        private void CheckQueryUseCases(ApplicationConventionContext context, List<Type> types)
        {
            foreach (var type in types.Where(t => !t.IsAbstract))
            {
                var result = type.FindGenericBase(typeof(QueryUseCaseBase<,,>))?.GetGenericArguments()[2]
                    ?? type.FindGenericBase(typeof(QueryWithCriteriaUseCaseBase<,,,>))?.GetGenericArguments()[3];
                if (null == result || !result.IsSingletonLookup()) continue;

                context.Report(this, type, string.Empty, $"fetches the singleton lookup {result.Name} as a query, " +
                    "which is neither cached nor dropped when its singleton changes: derive the use case from " +
                    "SingletonLookupUseCaseBase");
            }
        }

        // A13: a cached lookup is dropped when its entity changes only through the entity use case bases
        private void CheckLookupsDropped(ApplicationConventionContext context, List<Type> types)
        {
            var changed = new HashSet<Type>();
            foreach (var type in types)
            {
                var entity = type.FindGenericBase(typeof(CreateEntityUseCaseBase<,,>))?.GetGenericArguments()[2]
                    ?? type.FindGenericBase(typeof(UpdateEntityUseCaseBase<,,>))?.GetGenericArguments()[2]
                    ?? type.FindGenericBase(typeof(DeleteEntityUseCaseBase<,,>))?.GetGenericArguments()[2]
                    ?? type.FindGenericBase(typeof(UpdateSingletonUseCaseBase<,,>))?.GetGenericArguments()[2];
                if (null == entity || entity.ContainsGenericParameters || !changed.Add(entity)) continue;

                foreach (var child in entity.GetChildEntityTypes()) changed.Add(child);
            }

            foreach (var type in types.Where(t => !t.IsAbstract && t.IsLookup() && !IsRepositoryDerived(t)))
            {
                var lifetime = ClientCacheLifetimeAttribute.GetLifetime(type);
                if (lifetime.HasValue && lifetime.Value <= TimeSpan.Zero) continue; // not cached

                var entity = type.GetLookupEntityType();
                if (null == entity || changed.Contains(entity)) continue;

                context.Report(this, type, null, string.Empty, $"is cached on the client, but no use case checked " +
                    $"creates, updates or deletes {entity.Name} through the entity use case bases (itself or as a child " +
                    "entity): the cached list is dropped only when it expires, not when the data changes (turn caching " +
                    "off with [ClientCacheLifetime(0)] for a lookup changed elsewhere)", ConventionSeverity.Warning);
            }
        }

        // A14: an override of InvalidateClientCache that does not call the base drops none of the defaults (the entity's
        // values and its child entities')
        private void CheckInvalidationOverrides(ApplicationConventionContext context, List<Type> types)
        {
            foreach (var type in types.Where(t => null != t.FindGenericBase(typeof(CreateEntityUseCaseBase<,,>))
                || null != t.FindGenericBase(typeof(UpdateEntityUseCaseBase<,,>))
                || null != t.FindGenericBase(typeof(DeleteEntityUseCaseBase<,,>))
                || null != t.FindGenericBase(typeof(UpdateSingletonUseCaseBase<,,>))))
            {
                var method = type.GetMethod("InvalidateClientCache", BindingFlags.Instance | BindingFlags.NonPublic
                    | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (null == method || method.GetBaseDefinition() == method || CallsBase(method)) continue;

                context.Report(this, type, method, method.Name, "overrides InvalidateClientCache without calling the " +
                    "base: the entity's cached values and its child entities' are no longer dropped after a change (call " +
                    "base.InvalidateClientCache())", ConventionSeverity.Warning);
            }
        }

        // a non-virtual call to an InvalidateClientCache of a base class (base.InvalidateClientCache()); unreadable IL
        // is not judged
        private static bool CallsBase(MethodInfo method)
        {
            try
            {
                return ILReader.Read(method)
                    .Where(i => i.OpCode == OpCodes.Call)
                    .Select(i => ILReader.ResolveMethod(method, i))
                    .Any(m => null != m && m.Name == method.Name && m.DeclaringType != method.DeclaringType
                        && m.DeclaringType.IsAssignableFrom(method.DeclaringType));
            }
            catch (Exception)
            {
                return true;
            }
        }

        // the repository's derived class of a concrete lookup: no serialization constructor of its own
        private static bool IsRepositoryDerived(Type type)
        {
            for (var current = type.BaseType; null != current && current != typeof(object); current = current.BaseType)
                if (!current.IsAbstract && current.IsLookup())
                    return !type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        .Any(c => c.IsDefined(typeof(SerializationConstructorAttribute), false));

            return false;
        }
    }
}
