using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Reflection
{
    /// <summary>
    /// Extensions for common reflection tasks.
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// Gets a list of custom attributes of type TAttribute for the (class or interface) type specified.
        /// Includes attributes defined by the ancestor classes and interfaces.
        /// </summary>
        /// <typeparam name="TAttribute">a type of the custom attribute to get</typeparam>
        /// <param name="type"></param>
        public static List<TAttribute> GetCustomAttributesWithInheritance<TAttribute>(
            this Type type) where TAttribute : Attribute
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            var result = new List<TAttribute>();

            foreach (var inheritedType in GetInheritedTypes(type))
            {
                var attributes = inheritedType.GetCustomAttributes(typeof(TAttribute), false);
                if (null != attributes && attributes.Length > 0)
                    result.AddRange(attributes.Cast<TAttribute>());
            }

            foreach (var interfaceType in GetAllInterfaces(type))
            {
                var attributes = interfaceType.GetCustomAttributes(typeof(TAttribute), false);
                if (null != attributes && attributes.Length > 0)
                    result.AddRange(attributes.Cast<TAttribute>());
            }

            return result;
        }

        /// <summary>
        /// Gets a list of custom attributes of type TAttribute for the property specified.
        /// Includes attributes defined for the same property by the ancestor classes and interfaces.
        /// </summary>
        /// <typeparam name="TAttribute">a type of the custom attribute to get</typeparam>
        /// <param name="prop"></param>
        public static List<TAttribute> GetCustomAttributesWithInheritance<TAttribute>(
            this PropertyInfo prop) where TAttribute : Attribute
        {
            if (null == prop) throw new ArgumentNullException(nameof(prop));

            var result = new List<TAttribute>();

            foreach (var iProp in GetInheritedProperties(prop))
            {
                var attributes = iProp.GetCustomAttributes(typeof(TAttribute), false);
                if (null != attributes && attributes.Length > 0)
                    result.AddRange(attributes.Select(a => (TAttribute)a));
            }

            foreach (var iProp in GetInterfaceProperties(prop))
            {
                var attributes = iProp.GetCustomAttributes(typeof(TAttribute), false);
                if (null != attributes && attributes.Length > 0)
                    result.AddRange(attributes.Select(a => (TAttribute)a));
            }

            return result;
        }

        /// <summary>
        /// Gets a first custom attribute of type TAttribute for the property specified.
        /// Includes attributes defined for the same property by the ancestor classes and interfaces.
        /// </summary>
        /// <typeparam name="TAttribute">a type of the custom attribute to get</typeparam>
        /// <param name="prop"></param>
        /// <remarks>First checks attribute on the prop itself, then inherited prop and finaly interface prop</remarks>
        public static TAttribute GetCustomAttributeWithInheritance<TAttribute>(
            this PropertyInfo prop) where TAttribute : Attribute
        {
            if (null == prop) throw new ArgumentNullException(nameof(prop));

            var selfAttributes = prop.GetCustomAttributes(typeof(TAttribute), false);
            if (null != selfAttributes && selfAttributes.Length > 0)
                return (TAttribute)selfAttributes[0];

            foreach (var iProp in GetInheritedProperties(prop))
            {
                var result = iProp.GetCustomAttributes(typeof(TAttribute), false);
                if (null != result && result.Length > 0) return (TAttribute)result[0];
            }

            foreach (var iProp in GetInterfaceProperties(prop))
            {
                var result = iProp.GetCustomAttributes(typeof(TAttribute), false);
                if (null != result && result.Length > 0) return (TAttribute)result[0];
            }

            return null;
        }

        /// <summary>
        /// Gets a type level attribute (not inherited through base classes) declared on the type itself or, if not, on
        /// the most specific of its interfaces (incl. interfaces inherited by its interfaces and by its base classes)
        /// that declare it: an interface declaring it that another declaring interface inherits is skipped.
        /// </summary>
        /// <typeparam name="TAttribute">a type of the attribute to get</typeparam>
        /// <param name="type">the class or interface</param>
        /// <param name="interfaceFilter">the interfaces to consider; null for all</param>
        /// <param name="declaredOn">the type that declares the attribute found; null if none</param>
        /// <param name="ambiguous">the most specific declaring interfaces, if more than one (unrelated) declare it
        /// (the first by full name is returned); otherwise empty</param>
        internal static TAttribute GetTypeAttributeWithInterfaces<TAttribute>(this Type type,
            Func<Type, bool> interfaceFilter, out Type declaredOn, out IReadOnlyList<Type> ambiguous)
            where TAttribute : Attribute
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            ambiguous = Array.Empty<Type>();

            var own = type.GetCustomAttribute<TAttribute>(false);
            if (null != own)
            {
                declaredOn = type;
                return own;
            }

            // GetInterfaces returns every interface, also those inherited by interfaces and by base classes
            var candidates = type.GetInterfaces()
                .Where(i => null == interfaceFilter || interfaceFilter(i))
                .Where(i => i.IsDefined(typeof(TAttribute), false))
                .ToList();
            var mostSpecific = candidates
                .Where(c => !candidates.Any(d => d != c && c.IsAssignableFrom(d)))
                .OrderBy(c => c.FullName, StringComparer.Ordinal)
                .ToList();

            if (mostSpecific.Count < 1)
            {
                declaredOn = null;
                return null;
            }

            if (mostSpecific.Count > 1) ambiguous = mostSpecific.AsReadOnly();
            declaredOn = mostSpecific[0];
            return declaredOn.GetCustomAttribute<TAttribute>(false);
        }

        /// <summary>
        /// Gets a first custom attribute of type TAttribute for the property specified, and the property (of the same
        /// type, an ancestor class or an interface) that declares it. Searches as
        /// <see cref="GetCustomAttributeWithInheritance{TAttribute}(PropertyInfo)"/>.
        /// </summary>
        /// <typeparam name="TAttribute">a type of the custom attribute to get</typeparam>
        /// <param name="prop">the property</param>
        /// <param name="declaredOn">the property declaring the attribute found; null if none</param>
        internal static TAttribute GetCustomAttributeWithInheritance<TAttribute>(
            this PropertyInfo prop, out PropertyInfo declaredOn) where TAttribute : Attribute
        {
            if (null == prop) throw new ArgumentNullException(nameof(prop));

            foreach (var iProp in GetInheritedProperties(prop)
                .Concat(GetInterfaceProperties(prop)))
            {
                var result = iProp.GetCustomAttributes(typeof(TAttribute), false);
                if (null != result && result.Length > 0)
                {
                    declaredOn = iProp;
                    return (TAttribute)result[0];
                }
            }

            declaredOn = null;
            return null;
        }

        /// <summary>
        /// Gets public instance properties for a class or interface.
        /// Solves GetProperties() for interfaces problem.
        /// </summary>
        /// <typeparam name="T">a type to get public properties for</typeparam>
        /// <returns>public instance properties for a class or interface</returns>
        public static PropertyInfo[] GetPublicProperties<T>()
            where T : class
        {
            return typeof(T).GetPublicProperties();
        }

        /// <summary>
        /// Gets public instance properties for a class or interface.
        /// Solves GetProperties() for interfaces problem.
        /// </summary>
        /// <typeparam name="T">a type to get public properties for</typeparam>
        /// <param name="filter">a property filter method</param>
        /// <returns>public instance properties for a class or interface</returns>
        public static PropertyInfo[] GetPublicProperties<T>(Func<PropertyInfo, bool> filter)
            where T : class
        {
            return typeof(T).GetPublicProperties(filter);
        }

        /// <summary>
        /// Gets public instance properties for a class or interface.
        /// Solves GetProperties() for interfaces problem.
        /// </summary>
        /// <param name="forType">a type to get public properties for</param>
        /// <returns>public instance properties for a class or interface</returns>
        public static PropertyInfo[] GetPublicProperties(this Type forType)
        {
            if (null == forType) throw new ArgumentNullException(nameof(forType));

            if (forType.IsClass)
            {
                return forType.GetProperties(BindingFlags.Public | BindingFlags.Instance);
            }

            if (forType.IsInterface)
            {
                var result = new Dictionary<string, PropertyInfo>(
                    StringComparer.OrdinalIgnoreCase);
                foreach (var prop in forType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
                {
                    result.Add(prop.Name, prop);
                }

                foreach (var implementedInterface in forType.GetInterfaces())
                {
                    foreach (var prop in implementedInterface.GetProperties(
                        BindingFlags.Public | BindingFlags.Instance))
                    {
                        if (!result.ContainsKey(prop.Name)) result.Add(prop.Name, prop);
                    }
                }

                return result.Select(e => e.Value).ToArray();
            }

            throw new InvalidOperationException(
                $"Method {nameof(GetPublicProperties)} can only handle classes and interfaces while {forType.FullName} is not.");
        }

        /// <summary>
        /// Gets public instance properties for a class or interface.
        /// Solves GetProperties() for interfaces problem.
        /// </summary>
        /// <param name="forType">a type to get public properties for</param>
        /// <param name="filter">a property filter method</param>
        /// <returns>public instance properties for a class or interface</returns>
        public static PropertyInfo[] GetPublicProperties(this Type forType,
            Func<PropertyInfo, bool> filter)
        {
            if (null == forType) throw new ArgumentNullException(nameof(forType));
            if (null == filter) throw new ArgumentNullException(nameof(filter));

            if (forType.IsClass)
            {
                return forType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => filter(p)).ToArray();
            }

            if (forType.IsInterface)
            {
                var result = new Dictionary<string, PropertyInfo>(
                    StringComparer.OrdinalIgnoreCase);
                foreach (var prop in forType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => filter(p)))
                {
                    result.Add(prop.Name, prop);
                }

                foreach (var implementedInterface in forType.GetInterfaces())
                {
                    foreach (var prop in implementedInterface.GetProperties(
                        BindingFlags.Public | BindingFlags.Instance)
                        .Where(p => filter(p)))
                    {
                        if (!result.ContainsKey(prop.Name)) result.Add(prop.Name, prop);
                    }
                }

                return result.Select(e => e.Value).ToArray();
            }

            throw new InvalidOperationException(
                $"Method {nameof(GetPublicProperties)} can only handle classes and interfaces while {forType.FullName} is not.");
        }

        /// <summary>
        /// Gets a value indicating whether <paramref name="type"/> value can be assigned to
        /// <paramref name="destinationType"/> variable including implicit conversions.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="destinationType">type to check assignability to</param>
        /// <returns>a value indicating whether <paramref name="type"/> value can be assigned to
        /// <paramref name="destinationType"/> variable including implicit conversions</returns>
        /// <remarks><see cref="Type.IsAssignableFrom"/> ignores implicit conversions</remarks>
        public static bool IsConvertableTo(this Type type, Type destinationType)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));
            if (null == destinationType) throw new ArgumentNullException(nameof(destinationType));

            if (type == destinationType || destinationType.IsAssignableFrom(type))
                return true;

            return (from method in type.GetMethods(BindingFlags.Static |
                                                   BindingFlags.Public |
                                                   BindingFlags.FlattenHierarchy)
                    where method.Name == "op_Implicit" &&
                          method.ReturnType == destinationType
                    select method
                    ).Count() > 0;
        }


        private static List<PropertyInfo> GetInheritedProperties(PropertyInfo prop)
        {
            var result = new List<PropertyInfo>() { prop };
            if (null != prop.DeclaringType?.BaseType)
            {
                foreach (var inheritedProp in prop.DeclaringType.BaseType.GetProperties()
                    .Where(p => p.Name == prop.Name))
                {
                    result.AddRange(GetInheritedProperties(inheritedProp));
                }
            }
            return result;
        }

        // the same-named properties of every interface the class implements, each interface once: GetInterfaces already
        // lists the interfaces inherited by interfaces and base classes, and GetProperties on an interface returns only
        // its own; the class is the one the property was read from, so an interface that only a derived class
        // implements counts for a property its base class declares
        private static List<PropertyInfo> GetInterfaceProperties(PropertyInfo prop)
        {
            var type = prop.ReflectedType ?? prop.DeclaringType;
            if (null == type || type.IsInterface) return new List<PropertyInfo>();

            return type.GetInterfaces()
                .SelectMany(i => i.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                .Where(p => p.Name == prop.Name)
                .ToList();
        }

        private static List<Type> GetInheritedTypes(Type type)
        {
            var result = new List<Type>() { type };
            if (null != type.BaseType)
            {
                result.AddRange(GetInheritedTypes(type.BaseType));
            }
            return result;
        }

        private static List<Type> GetAllInterfaces(Type type)
        {
            var result = new List<Type>();

            if (type.IsInterface) result.Add(type);

            foreach (var interfaceType in type.GetInterfaces())
            {
                result.Add(interfaceType);
            }

            return result.Distinct().ToList();
        }

        private static List<Type> GetInheritedInterfaces(Type interfaceType)
        {
            var result = new List<Type> { interfaceType };
            foreach (var inheritedInterface in interfaceType.GetInterfaces())
            {
                result.AddRange(GetInheritedInterfaces(inheritedInterface));
            }
            return result;
        }

        /// <summary>
        /// Gets the method that declares an attribute: the method itself, or the nearest method it overrides that
        /// declares it (an attribute inherited by an override belongs to the assembly of the method declaring it).
        /// </summary>
        /// <returns>the declaring method; null if neither declares the attribute</returns>
        internal static MethodInfo FindAttributeDeclaringMethod<TAttribute>(this MethodInfo method)
            where TAttribute : Attribute
        {
            for (var current = method; null != current; current = GetOverriddenMethod(current))
            {
                if (current.IsDefined(typeof(TAttribute), false)) return current;
            }
            return null;
        }

        private static MethodInfo GetOverriddenMethod(MethodInfo method)
        {
            if (!method.IsVirtual || null == method.DeclaringType) return null;

            var baseDefinition = method.GetBaseDefinition();
            if (baseDefinition.DeclaringType == method.DeclaringType) return null;   // a new slot: overrides nothing

            var parameterTypes = method.GetParameters().Select(p => p.ParameterType).ToArray();
            for (var type = method.DeclaringType.BaseType; null != type; type = type.BaseType)
            {
                var candidate = type.GetMethod(method.Name, BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly, null, parameterTypes, null);
                if (null == candidate) continue;
                var candidateBase = candidate.GetBaseDefinition();
                if (candidateBase.Module == baseDefinition.Module && candidateBase.MetadataToken == baseDefinition.MetadataToken)
                    return candidate;
            }
            return null;
        }


        #region Enum Localization

        /// <summary>
        /// Gets a localized name of an enum value (see <see cref="Metadata.IEnumMetadata.GetDisplayName"/>):
        /// the name declared by <see cref="DisplayAttribute"/>, the member name if none; flag combinations are composed.
        /// </summary>
        /// <typeparam name="TEnum">type of enum (could be nullable)</typeparam>
        /// <param name="value">the value; empty string for null</param>
        public static string GetEnumDisplayName<TEnum>(this TEnum value)
            => null == value ? string.Empty
                : DefaultMetadataProvider.GetDefaultEnumMetadata(typeof(TEnum)).GetDisplayName(value);

        /// <summary>
        /// Gets a localized short name of an enum value (see <see cref="Metadata.IEnumMetadata.GetDisplayShortName"/>).
        /// </summary>
        /// <typeparam name="TEnum">type of enum (could be nullable)</typeparam>
        /// <param name="value">the value; empty string for null</param>
        public static string GetEnumDisplayShortName<TEnum>(this TEnum value)
            => null == value ? string.Empty
                : DefaultMetadataProvider.GetDefaultEnumMetadata(typeof(TEnum)).GetDisplayShortName(value);

        /// <summary>
        /// Gets a localized description of an enum value (see <see cref="Metadata.IEnumMetadata.GetDisplayDescription"/>).
        /// </summary>
        /// <typeparam name="TEnum">type of enum (could be nullable)</typeparam>
        /// <param name="value">the value; empty string for null</param>
        public static string GetEnumDisplayDescription<TEnum>(this TEnum value)
            => null == value ? string.Empty
                : DefaultMetadataProvider.GetDefaultEnumMetadata(typeof(TEnum)).GetDisplayDescription(value);

        #endregion
    }
}
