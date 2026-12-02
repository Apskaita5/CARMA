using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Reflection;
using Newtonsoft.Json.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Walks the type graph of a subject's values crossing the data portal (a use case's parameters and result, a
    /// lookup) with a contract resolver of the check's own, so that the walk is exactly what the data portal will
    /// serialize (ignored members, converters, DTOs) and nothing is cached afterwards. Costly (Json contracts): unit
    /// tests only.
    /// </summary>
    internal sealed class DataPortalWalker
    {
        private readonly DataPortalContractResolver _resolver;
        private readonly Action<MemberInfo, string, string> _fail;
        private readonly HashSet<(Type, MemberInfo)> _visited = new HashSet<(Type, MemberInfo)>();
        private readonly HashSet<(MemberInfo, string)> _reported = new HashSet<(MemberInfo, string)>();
        private readonly bool _domainObjectsAsDto;


        /// <summary>Creates a walker over one subject (a use case or a lookup).</summary>
        /// <param name="resolver">the contract resolver of the check, shared by its subjects</param>
        /// <param name="fail">reports a violation of the subject: the member at fault (the innermost property or field
        /// on the path, or else the method taking or returning the value; null for none), a path in its graph, and what
        /// is wrong</param>
        /// <param name="domainObjectsAsDto">whether a domain object is allowed as a top-level value, sent as its DTO (a
        /// use case's); false where none is allowed at any depth (a repository's, which takes and returns DTOs)</param>
        public DataPortalWalker(DataPortalContractResolver resolver, Action<MemberInfo, string, string> fail,
            bool domainObjectsAsDto = true)
        {
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            _fail = fail ?? throw new ArgumentNullException(nameof(fail));
            _domainObjectsAsDto = domainObjectsAsDto;
        }


        /// <summary>
        /// Walks a value's type graph.
        /// </summary>
        /// <param name="type">the type of the value</param>
        /// <param name="path">where the value is, e.g. <c>parameter 0 (criteria)</c></param>
        /// <param name="topLevel">whether the value is a parameter or the result itself, where a domain object travels as
        /// its DTO</param>
        /// <param name="member">the member holding the value: the property or field it is read from, or the method
        /// taking or returning it; null for none (a lookup itself)</param>
        public void ValidateValue(Type type, string path, bool topLevel, MemberInfo member)
        {
            void Fail(string message) => Report(member, path, message);

            type = type.UnwrapNullable();

            if (typeof(FileContent).IsAssignableFrom(type) || type == typeof(Type)) return;

            if (typeof(Stream).IsAssignableFrom(type))
            {
                Fail($"a {nameof(Stream)} cannot cross the data portal, use {nameof(FileContent)} instead");
                return;
            }

            if (type.ContainsGenericParameters) return;

            // domain objects: as their DTO at the top level only
            Type dtoType;
            try
            {
                dtoType = RemoteValueDescriptor.FindDtoType(type);
            }
            catch (NotSupportedException ex)
            {
                Fail(ex.Message);
                return;
            }

            // a rich domain object: state tracking and binding; lookups (which are IDomainObject too) are values
            if (null != dtoType || type.IsDomainObjectLike())
            {
                if (!_domainObjectsAsDto)
                {
                    Fail($"domain object {type} is not allowed here: only its DTO is");
                    return;
                }
                if (!topLevel)
                {
                    Fail($"domain object {type} is nested in a value; only a top-level parameter or " +
                        "result travels as its DTO");
                    return;
                }

                if (null == dtoType)
                {
                    Fail($"domain object {type} does not implement IDtoSerializable<TDto>, so it cannot cross the data portal");
                    return;
                }

                path += $" (as {dtoType.Name})";
                type = dtoType;
            }

            // a type is walked once per member holding it, so that each member can be excused alone; a member's
            // violation is reported once, at the first path reaching it
            if (!_visited.Add((type, member))) return;

            if (type == typeof(object))
            {
                Fail("an untyped (object) value cannot be deserialized to what was sent");
                return;
            }

            JsonContract contract;
            try
            {
                contract = _resolver.ResolveContract(type);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException
                || ex is Newtonsoft.Json.JsonException)
            {
                // e.g. a serialization constructor that is not private, or whose parameters don't match
                Fail(ex.Message);
                return;
            }

            // a converter decides the JSON itself (e.g. an entity identity)
            if (null != contract.Converter) return;

            switch (contract)
            {
                case JsonPrimitiveContract _:   // JsonStringContract (a type converter to string) included
                    return;

                case JsonLinqContract _:
                    Fail("untyped JSON (JToken) is not allowed; declare a type");
                    return;

                case JsonArrayContract array:
                    if (null == array.CollectionItemType)
                    {
                        Fail("a non-generic collection is untyped; use a generic one");
                        return;
                    }
                    if (array.CreatedType.IsAbstract || array.CreatedType.IsInterface)
                    {
                        Fail($"collection type {type} cannot be created; use an array, List<T> or a generic collection interface");
                        return;
                    }
                    ValidateValue(array.CollectionItemType, path + "[]", false, member);
                    return;

                case JsonDictionaryContract dictionary:
                    if (null == dictionary.DictionaryKeyType || null == dictionary.DictionaryValueType)
                    {
                        Fail("a non-generic dictionary is untyped; use a generic one");
                        return;
                    }
                    if (dictionary.CreatedType.IsAbstract || dictionary.CreatedType.IsInterface)
                    {
                        Fail($"dictionary type {type} cannot be created; use Dictionary<TKey, TValue> or a generic dictionary interface");
                        return;
                    }
                    // the key type is checked by the contract resolver itself, which refused the contract above
                    ValidateValue(dictionary.DictionaryValueType, path + "{}", false, member);
                    return;

                case JsonObjectContract obj:
                    ValidateObject(type, obj, path, member);
                    return;

                default:
                    Fail($"type {type} cannot cross the data portal ({contract.GetType().Name})");
                    return;
            }
        }

        private void ValidateObject(Type type, JsonObjectContract contract, string path, MemberInfo member)
        {
            void Fail(string message) => Report(member, path, message);

            if (type.IsInterface || type.IsAbstract)
            {
                Fail($"{(type.IsInterface ? "interface" : "abstract class")} {type} cannot be " +
                    "deserialized; declare a concrete type");
                return;
            }

            var constructor = DataPortalContractResolver.GetSerializationConstructor(type);

            var isLookup = type.IsLookup();
            if (null == constructor && (isLookup || typeof(QueryResultBase).IsAssignableFrom(type)))
            {
                Fail($"{(isLookup ? "lookup" : "query result")} {type} has no constructor marked with " +
                    "[SerializationConstructor]");
            }
            else if (null == constructor && !type.IsValueType && !CanCreate(type))
            {
                Fail($"{type} has neither a public parameterless constructor nor a [SerializationConstructor]");
            }

            foreach (var property in contract.Properties.Where(p => !p.Ignored && null != p.PropertyType))
            {
                ValidateValue(property.PropertyType, $"{path}.{property.PropertyName}", false,
                    FindMember(property) ?? member);
            }
        }

        private void Report(MemberInfo member, string path, string message)
        {
            if (null == member || _reported.Add((member, message))) _fail(member, path, message);
        }

        /// <summary>
        /// The property or field a Json property is read from; null if not found.
        /// </summary>
        private static MemberInfo FindMember(JsonProperty property)
        {
            if (null == property.DeclaringType || string.IsNullOrEmpty(property.UnderlyingName)) return null;
            return property.DeclaringType.GetMember(property.UnderlyingName,
                    MemberTypes.Property | MemberTypes.Field,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .FirstOrDefault();
        }

        /// <summary>
        /// Whether Json.NET can create the type without a serialization constructor: a public parameterless
        /// constructor, or a single public constructor (which it then uses).
        /// </summary>
        private static bool CanCreate(Type type)
        {
            var constructors = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public);
            return constructors.Any(c => c.GetParameters().Length == 0) || constructors.Length == 1;
        }
    }
}
