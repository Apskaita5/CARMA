using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks the shape of lookups and query results (<see cref="CarmaRules.ReadOnlyShape"/>).
    /// </summary>
    internal sealed class ReadOnlyShapeRule : IConventionRule
    {
        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags DeclaredAny = DeclaredInstance | BindingFlags.Static;
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly HashSet<Type> ReadOnlyInterfaces = new HashSet<Type>
        {
            typeof(IEnumerable<>), typeof(IReadOnlyCollection<>), typeof(IReadOnlyList<>), typeof(IReadOnlyDictionary<,>)
        };


        public string Name => CarmaRules.ReadOnlyShape;

        public ConventionScope Scope => ConventionScope.Both;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            var framework = typeof(QueryResultBase).Assembly;
            var candidates = context.Types
                .Where(t => t.IsClass && t.Assembly != framework && (t.IsLookup() || t.IsQueryResult()))
                .ToList();

            var shared = new HashSet<Type>();
            foreach (var type in candidates)
            {
                var concreteBase = GetConcreteBase(type);
                if (null != concreteBase && !DeclaresSerializationConstructor(type))
                {
                    CheckFiller(context, type);
                    continue;
                }

                var isLookup = type.IsLookup();
                // A11: a variant of a concrete lookup or query result (it crosses the wire under its own type)
                if (null != concreteBase) context.Report(this, type, string.Empty, $"derives from the concrete " +
                    $"{(isLookup ? "lookup" : "query result")} {concreteBase.Name}: only the repository's derived class " +
                    "does; derive both from an abstract base");

                CheckConstructors(context, type, isLookup);
                CheckMembers(context, type, isLookup);
                if (isLookup) CheckNestedLookups(context, type);
                if (!type.IsAbstract && !type.ContainsGenericParameters) CheckStoredValues(context, type);

                if (isLookup || type.IsSingletonLookup()) CollectShared(type, shared);
            }

            foreach (var type in shared.Where(t => t.Assembly != framework && context.Types.Contains(t)))
                CheckSharedTypes(context, type);
        }


        // A1: built by the repository's derived class and the serializer only
        private void CheckConstructors(ConventionContext context, Type type, bool isLookup)
        {
            var kind = isLookup ? "lookup" : "query result";

            if (type.IsSealed) context.Report(this, type, string.Empty, $"is sealed: the repository fills a {kind} " +
                "through a derived class of its own");

            foreach (var constructor in type.GetConstructors(BindingFlags.Instance | BindingFlags.Public))
                context.Report(this, type, constructor, ".ctor", $"has a public constructor: nothing but the " +
                    $"repository's derived class and the serializer builds a {kind} (make it protected)");

            if (type.IsAbstract || type.ContainsGenericParameters) return;

            var parameterless = type.GetConstructor(AnyInstance, null, Type.EmptyTypes, null);
            if (null == parameterless || !(parameterless.IsFamily || parameterless.IsFamilyOrAssembly))
                context.Report(this, type, string.Empty, "has no protected parameterless constructor, which the " +
                    "repository's derived class calls");

            var serialization = type.GetConstructors(AnyInstance)
                .Where(c => c.IsDefined(typeof(SerializationConstructorAttribute), false)).ToList();
            if (serialization.Count < 1) context.Report(this, type, string.Empty, $"has no [SerializationConstructor]: " +
                $"a {kind} crosses the data portal through it");
            else if (serialization.Any(c => !c.IsPrivate)) context.Report(this, type, ".ctor", "has a " +
                "[SerializationConstructor] that is not private: it exists for the serializer only");
        }

        // A2: values are set by the repository through protected setters; a lookup has no calculated values
        private void CheckMembers(ConventionContext context, Type type, bool isLookup)
        {
            foreach (var field in type.GetFields(DeclaredInstance).Where(f => f.IsPublic))
                context.Report(this, type, field, field.Name, "is a public field: a read-only value is held behind a " +
                    "property with a protected setter");

            foreach (var property in type.GetProperties(DeclaredInstance)
                .Where(p => p.GetIndexParameters().Length < 1 && !IsExplicitImplementation(p)))
            {
                var setter = property.GetSetMethod(true);
                if (null != setter && setter.IsPublic)
                {
                    context.Report(this, type, property, property.Name, "has a public setter: a read-only value is " +
                        "set by the repository's derived class (make it protected)");
                    continue;
                }

                // a non-public property is a helper, like a method: neither a value of the lookup nor serialized
                if (!isLookup || null == property.GetGetMethod(false)) continue;
                if (null != setter && (setter.IsFamily || setter.IsFamilyOrAssembly)) continue;

                context.Report(this, type, property, property.Name, null == setter
                    ? "has no setter: a lookup has no calculated properties, only its entity's own values, set by the " +
                      "repository through protected setters (use a method for a calculation)"
                    : "has a private setter: a lookup's values are set by the repository through protected setters");

            }
        }

        // A12: a lookup holds its own entity's data: a nested lookup is one of the entity's children (e.g. the rates of a
        // tax), never another entity joined (a foreign key is its identity); query results are allowed
        private void CheckNestedLookups(ConventionContext context, Type type)
        {
            var entity = type.GetLookupEntityType();
            var children = null != entity && entity.IsDomainObject() ? entity.GetChildEntityTypes() : Array.Empty<Type>();

            foreach (var property in type.GetProperties(DeclaredInstance)
                .Where(p => p.GetIndexParameters().Length < 1 && null != p.GetGetMethod(false)))
            {
                foreach (var nested in ReferencedTypes(property.PropertyType).Where(t => t.IsClass && t.IsLookup())
                    .Distinct())
                {
                    var nestedEntity = nested.GetLookupEntityType();
                    if (children.Contains(nestedEntity)) continue;

                    context.Report(this, type, property, property.Name, $"holds the lookup {nested.Name} of " +
                        $"{nestedEntity?.Name}, which is not a child entity of {entity?.Name}: a lookup holds its own " +
                        "entity's data only (refer to another entity by its identity, DomainEntityIdentity<T>)");
                }
            }
        }

        // A2 (stored values) and A3 (a getter returning a field, by IL): every stored value travels by the
        // serialization constructor
        private void CheckStoredValues(ConventionContext context, Type type)
        {
            var constructor = type.GetConstructors(AnyInstance)
                .FirstOrDefault(c => c.IsDefined(typeof(SerializationConstructorAttribute), false));
            if (null == constructor) return; // reported by CheckConstructors

            var parameters = constructor.GetParameters();
            var readIl = context.Scope.HasFlag(ConventionScope.UnitTest);
            var seen = new HashSet<string>(StringComparer.Ordinal);

            for (var current = type; null != current && current != typeof(object); current = current.BaseType)
            {
                foreach (var property in current.GetProperties(DeclaredInstance)
                    .Where(p => p.GetIndexParameters().Length < 1 && !IsExplicitImplementation(p)))
                {
                    if (!seen.Add(property.Name)) continue; // overridden or hidden in a derived type
                    if (null == property.GetGetMethod(false)) continue; // not serialized

                    var setter = property.GetSetMethod(true);
                    if (null != setter && setter.IsPublic) continue; // set by the serializer (and reported)

                    var stored = null != setter || null != current.GetField($"<{property.Name}>k__BackingField",
                        DeclaredInstance);
                    var byIl = !stored && readIl && ReturnsField(property.GetGetMethod(true));
                    if (!stored && !byIl) continue;

                    if (parameters.Any(p => p.ParameterType == property.PropertyType
                        && string.Equals(p.Name, property.Name, StringComparison.OrdinalIgnoreCase))) continue;

                    context.Report(this, type, property, property.Name, byIl
                        ? "returns a field, so it holds a stored (calculated) value, but the serialization constructor " +
                          "has no parameter for it: the value is lost on the way (add one, or compute it in the getter)"
                        : "holds a stored value, but the serialization constructor has no parameter of the same name and " +
                          "type for it: the value is lost on the way");
                }
            }
        }

        // A4: the repository's derived class only sets values; it adds nothing a client could see or call
        private void CheckFiller(ConventionContext context, Type type)
        {
            foreach (var member in type.GetMembers(DeclaredAny).Where(m => m.MemberType != MemberTypes.Constructor
                && m.MemberType != MemberTypes.NestedType && IsPublic(m) && !IsOverride(m)
                && !(m is MethodInfo method && method.IsSpecialName)))
                context.Report(this, type, member, member.Name, "is a public member of a repository's derived lookup " +
                    "or query result: the derived class only sets the values, and adds nothing");
        }

        // A5: a shared (cached) value is never changed
        private void CheckSharedTypes(ConventionContext context, Type type)
        {
            foreach (var property in type.GetProperties(DeclaredInstance)
                .Where(p => p.GetIndexParameters().Length < 1 && null != p.GetGetMethod(false)))
            {
                if (IsShareable(property.PropertyType)) continue;

                context.Report(this, type, property, property.Name, $"is of a mutable type " +
                    $"({property.PropertyType.Name}), but the {(type.IsLookup() ? "lookup" : "result")} is cached and " +
                    "shared on the client: use an immutable value, a lookup, a query result, or a read-only collection " +
                    "interface of such (e.g. IReadOnlyList<T>)");
            }
        }


        /// <summary>
        /// The concrete lookup or query result a type derives from, if any: the repository's derived class (which sets
        /// the protected setters) derives from one, and declares no serialization constructor of its own.
        /// </summary>
        private static Type GetConcreteBase(Type type)
        {
            for (var current = type.BaseType; null != current && current != typeof(object); current = current.BaseType)
                if (!current.IsAbstract && (current.IsLookup() || current.IsQueryResult())) return current;

            return null;
        }

        private static bool DeclaresSerializationConstructor(Type type)
            => type.GetConstructors(DeclaredInstance).Any(c => c.IsDefined(typeof(SerializationConstructorAttribute), false));

        private static void CollectShared(Type type, HashSet<Type> shared)
        {
            if (null == type || !shared.Add(type)) return;

            foreach (var property in type.GetProperties(AnyInstance).Where(p => p.GetIndexParameters().Length < 1))
                foreach (var referenced in ReferencedQueryResults(property.PropertyType))
                    CollectShared(referenced, shared);
        }

        private static IEnumerable<Type> ReferencedQueryResults(Type type)
        => ReferencedTypes(type).Where(t => t.IsClass && t.IsQueryResult());

        // the type itself, an array's element type and generic arguments, at any depth
        private static IEnumerable<Type> ReferencedTypes(Type type)
        {
            if (null == type) yield break;
            yield return type;
            if (type.IsArray)
            {
                foreach (var referenced in ReferencedTypes(type.GetElementType())) yield return referenced;
                yield break;
            }
            if (!type.IsGenericType) yield break;

            foreach (var argument in type.GetGenericArguments())
                foreach (var referenced in ReferencedTypes(argument))
                    yield return referenced;
        }

        private static bool IsShareable(Type type)
        {
            if (type.IsImmutable() || type.IsLookup() || type.IsQueryResult()) return true;
            if (!type.IsGenericType) return false;

            var definition = type.GetGenericTypeDefinition();
            if (definition == typeof(Nullable<>)) return IsShareable(type.GetGenericArguments()[0]);

            return (ReadOnlyInterfaces.Contains(definition) || definition.Namespace == "System.Collections.Immutable")
                && type.GetGenericArguments().All(IsShareable);
        }

        /// <summary>
        /// Whether a getter only returns an instance field: <c>ldarg.0; ldfld; ret</c> (in a debug build with nops
        /// and a local in between), calling nothing.
        /// </summary>
        private static bool ReturnsField(MethodInfo getter)
        {
            if (null == getter || getter.IsStatic) return false;

            IReadOnlyList<ILInstruction> instructions;
            try
            {
                instructions = ILReader.Read(getter);
            }
            catch (Exception)
            {
                return false; // unreadable IL is not judged
            }

            var code = instructions.Where(i => i.OpCode != OpCodes.Nop).ToList();
            if (code.Any(i => i.IsCall || i.OpCode == OpCodes.Newobj)) return false;

            var loads = code.Select((i, n) => (i, n)).Where(x => x.i.OpCode == OpCodes.Ldfld).ToList();
            if (loads.Count != 1 || loads[0].n < 1 || code[loads[0].n - 1].OpCode != OpCodes.Ldarg_0) return false;

            var field = ILReader.ResolveField(getter, loads[0].i);
            return null != field && !field.IsStatic && field.DeclaringType.IsAssignableFrom(getter.DeclaringType);
        }

        private static bool IsExplicitImplementation(PropertyInfo property) => property.Name.Contains(".");

        private static bool IsPublic(MemberInfo member)
        {
            switch (member)
            {
                case FieldInfo field: return field.IsPublic;
                case MethodInfo method: return method.IsPublic;
                case PropertyInfo property: return property.GetAccessors(false).Length > 0;
                case EventInfo e: return e.GetAddMethod(false) != null;
                default: return false;
            }
        }

        private static bool IsOverride(MemberInfo member)
        {
            switch (member)
            {
                case MethodInfo method: return method.GetBaseDefinition() != method;
                case PropertyInfo property:
                    var accessor = property.GetAccessors(true).FirstOrDefault();
                    return null != accessor && accessor.GetBaseDefinition() != accessor;
                default: return false;
            }
        }
    }
}
