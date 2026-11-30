using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.UnitTests
{
    /// <summary>
    /// Checks the conventions of the metadata declarations of a single domain type or enum: declarations that compile
    /// but would fail or mislead later. Used at run time by the default metadata provider (every type and enum is
    /// checked once, when its metadata is built, which throws on a violation) and by
    /// <c>A5Soft.CARMA.Application.UnitTests.CarmaConventions</c>, which runs them for every type of an assembly
    /// (unit tests and plugins at startup) and adds the assembly wide checks (resources).
    /// </summary>
    /// <remarks>
    /// <para>Checked per type (<see cref="ValidateType"/>, <see cref="ValidateEnum"/>):</para>
    /// <list type="bullet">
    /// <item>an assembly declaring <see cref="DisplayAttribute"/>, <see cref="ClassDescriptionAttribute"/>,
    /// <see cref="UseCaseDescriptionAttribute"/> or <see cref="MethodDescriptionAttribute"/> on what it defines declares
    /// at least one valid <see cref="DisplayResourcesAttribute"/>;</item>
    /// <item><see cref="DataKindAttribute"/>: the kind is compatible with the property type; a round order only for
    /// fractional kinds, within 0..28 for decimal and 0..15 for double or float, and equal to the significant digits
    /// of the numeric rules on the same property (min. 15); a line count only for multi line kinds and positive;</item>
    /// <item><see cref="ListColumnAttribute"/> only on list items (query result items and domain objects that are not
    /// lookups), with operations and summary applicable to the data kind;</item>
    /// <item><see cref="VisibleWhenAttribute"/> names a bool instance property of the entity other than the property
    /// itself;</item>
    /// <item><see cref="LookupDisplayAttribute"/> only on lookups, naming distinct public properties that have
    /// metadata;</item>
    /// <item>an allowed values rule (<see cref="IAllowedValuesRule"/>) only on a lookup, enum or nullable enum
    /// property;</item>
    /// <item>no metadata attribute on a property ignored by metadata (<see cref="IgnorePropertyMetadataAttribute"/>),
    /// where it has no effect;</item>
    /// <item>no <c>System.ComponentModel.DataAnnotations.DisplayAttribute</c>, which CARMA ignores (a migration
    /// guard).</item>
    /// <item>a type without its own <see cref="ClassDescriptionAttribute"/> (or <see cref="UseCaseDescriptionAttribute"/>)
    /// does not inherit one from several unrelated interfaces, where the choice would be arbitrary;</item>
    /// </list>
    /// </remarks>
    public static class DomainConventions
    {
        private const string ForeignDisplayAttribute = "System.ComponentModel.DataAnnotations.DisplayAttribute";


        #region Declarations

        /// <summary>
        /// Checks the metadata declarations of a class or interface and its properties and methods.
        /// </summary>
        /// <param name="type">a class or interface (an entity, a lookup, a query result, a use case etc.)</param>
        /// <returns>every violation found; empty if none</returns>
        public static IReadOnlyList<ConventionViolation> ValidateType(Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            var violations = new List<ConventionViolation>();
            if (type.IsEnum)
            {
                violations.AddRange(ValidateEnum(type));
                return violations;
            }

            var classDescription = EntityMetadata.FindClassDescription(type, out var classDeclaredOn,
                out var ambiguousClassDescriptions);
            if (null != classDescription) CheckResources(type, string.Empty, classDeclaredOn.Assembly, violations);
            if (ambiguousClassDescriptions.Count > 0) violations.Add(new ConventionViolation(type, string.Empty,
                "inherits [ClassDescription] from unrelated interfaces " +
                $"({string.Join(", ", ambiguousClassDescriptions.Select(t => t.Name))}): declare its own"));

            var useCaseDescription = UseCaseMetadata.FindDescription(type, out var useCaseDeclaredOn,
                out var ambiguousUseCaseDescriptions);
            if (null != useCaseDescription) CheckResources(type, string.Empty, useCaseDeclaredOn.Assembly, violations);
            if (ambiguousUseCaseDescriptions.Count > 0) violations.Add(new ConventionViolation(type, string.Empty,
                "inherits [UseCaseDescription] from unrelated interfaces " +
                $"({string.Join(", ", ambiguousUseCaseDescriptions.Select(t => t.Name))}): declare its own"));

            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.IsDefined(typeof(MethodDescriptionAttribute), true)))
                CheckResources(type, method.Name, (method.DeclaringType ?? type).Assembly, violations);

            var properties = EntityMetadata.GetRelevantProperties(type);
            var propertyNames = new HashSet<string>(properties.Select(p => p.Name), StringComparer.Ordinal);

            ValidateLookupDisplay(type, propertyNames, violations);

            foreach (var property in properties) ValidateProperty(type, property, violations);

            foreach (var ignored in type.GetPublicProperties(p => !propertyNames.Contains(p.Name)))
            {
                if (HasMetadataAttribute(ignored)) violations.Add(new ConventionViolation(type, ignored.Name,
                    "is ignored by metadata ([IgnorePropertyMetadata]), so its metadata attributes have no effect"));
            }

            return violations;
        }

        /// <summary>
        /// Checks the metadata declarations of an enum: the assembly declaring display keys on its values declares
        /// resources.
        /// </summary>
        /// <param name="enumType">an enum type</param>
        /// <returns>every violation found; empty if none</returns>
        public static IReadOnlyList<ConventionViolation> ValidateEnum(Type enumType)
        {
            if (null == enumType) throw new ArgumentNullException(nameof(enumType));
            if (!enumType.IsEnum) throw new ArgumentException($"Type {enumType.FullName} is not an enum.",
                nameof(enumType));

            var violations = new List<ConventionViolation>();
            if (enumType.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Any(f => f.IsDefined(typeof(DisplayAttribute), false)))
                CheckResources(enumType, string.Empty, enumType.Assembly, violations);

            return violations;
        }

        private static void ValidateProperty(Type type, PropertyInfo property, List<ConventionViolation> violations)
        {
            var path = property.Name;

            if (property.GetCustomAttributes(true).Any(a => a.GetType().FullName == ForeignDisplayAttribute))
                violations.Add(new ConventionViolation(type, path, "carries System.ComponentModel.DataAnnotations." +
                    "DisplayAttribute, which CARMA ignores: use A5Soft.CARMA.Domain.Metadata.DataAnnotations.DisplayAttribute"));

            var display = property.GetCustomAttributeWithInheritance<DisplayAttribute>(out var displayDeclaredOn);
            if (null != display)
                CheckResources(type, path, (displayDeclaredOn.DeclaringType ?? property.DeclaringType).Assembly, violations);

            var dataKind = property.GetCustomAttributeWithInheritance<DataKindAttribute>();
            var kind = dataKind?.Kind ?? DataKindExtensions.InferFrom(property.PropertyType);
            if (null != dataKind) ValidateDataKind(type, property, dataKind, violations);

            var listColumn = property.GetCustomAttributeWithInheritance<ListColumnAttribute>();
            if (null != listColumn) ValidateListColumn(type, property, kind, listColumn, violations);

            var visibleWhen = property.GetCustomAttributeWithInheritance<VisibleWhenAttribute>();
            if (null != visibleWhen)
            {
                var condition = PropertyMetadata.FindInstanceProperty(type, visibleWhen.ConditionProperty);
                if (null == condition) violations.Add(new ConventionViolation(type, path,
                    $"[VisibleWhen] names {visibleWhen.ConditionProperty}, which is not an instance property of the entity"));
                else if (condition.PropertyType != typeof(bool)) violations.Add(new ConventionViolation(type, path,
                    $"[VisibleWhen] names {condition.Name}, which is not of type bool"));
                else if (condition.Name == property.Name) violations.Add(new ConventionViolation(type, path,
                    "[VisibleWhen] names the property itself"));
            }

            List<PropertyValidationAttribute> rules;
            try
            {
                rules = property.GetCustomAttributesWithInheritance<PropertyValidationAttribute>();
            }
            catch (Exception ex)
            {
                violations.Add(new ConventionViolation(type, path,
                    $"has an invalid validation attribute: {(ex.InnerException ?? ex).Message}"));
                return;
            }

            if (kind != DataKind.Lookup && kind != DataKind.Enum)
            {
                foreach (var rule in rules.Where(r => typeof(IAllowedValuesRule).IsAssignableFrom(r.RuleType)))
                    violations.Add(new ConventionViolation(type, path, $"has an allowed values rule " +
                        $"({rule.RuleType.Name}), but is neither a lookup nor an enum"));
            }

            if (null != dataKind?.RoundOrder)
            {
                var expected = System.Math.Min(dataKind.RoundOrder.Value, DataKindExtensions.MaxDoubleRoundOrder);
                foreach (var rule in rules)
                {
                    var digits = GetSignificantDigits(rule);
                    if (null != digits && digits.Value != expected) violations.Add(new ConventionViolation(type, path,
                        $"rounds to {dataKind.RoundOrder} decimal places, but rule {rule.GetType().Name} evaluates " +
                        $"{digits} significant digits: use the same app level constant for both"));
                }
            }
        }

        private static void ValidateDataKind(Type type, PropertyInfo property, DataKindAttribute dataKind,
            List<ConventionViolation> violations)
        {
            var path = property.Name;

            if (!dataKind.Kind.IsCompatibleWith(property.PropertyType))
                violations.Add(new ConventionViolation(type, path, $"declares data kind {dataKind.Kind}, " +
                    $"which is not compatible with its type {property.PropertyType.Name}"));

            if (null != dataKind.RoundOrder)
            {
                if (!dataKind.Kind.SupportsRoundOrder())
                    violations.Add(new ConventionViolation(type, path,
                        $"declares a round order, which is not applicable to data kind {dataKind.Kind}"));
                else
                {
                    var max = DataKindExtensions.GetMaxRoundOrder(property.PropertyType);
                    if (dataKind.RoundOrder < 0 || dataKind.RoundOrder > max)
                        violations.Add(new ConventionViolation(type, path,
                            $"declares round order {dataKind.RoundOrder}, out of range 0..{max}"));
                }
            }

            if (dataKind.Lines < 0)
                violations.Add(new ConventionViolation(type, path, "declares a negative line count"));
            else if (dataKind.Lines > 0 && !dataKind.Kind.SupportsLines())
                violations.Add(new ConventionViolation(type, path,
                    $"declares a line count, which is not applicable to data kind {dataKind.Kind}"));
        }

        private static void ValidateListColumn(Type type, PropertyInfo property, DataKind kind,
            ListColumnAttribute listColumn, List<ConventionViolation> violations)
        {
            var path = property.Name;

            if (!IsListItemCandidate(type)) violations.Add(new ConventionViolation(type, path, "declares [ListColumn], " +
                "but the type is not a list item (a query result item or a child domain object)"));

            var notApplicable = listColumn.Operations & ~kind.GetApplicableListOperations();
            if (notApplicable != ListOperations.None)
                violations.Add(new ConventionViolation(type, path,
                    $"declares list operations {notApplicable}, which are not applicable to data kind {kind}"));

            if (!kind.SupportsSummary(listColumn.Summary))
                violations.Add(new ConventionViolation(type, path,
                    $"declares summary {listColumn.Summary}, which is not applicable to data kind {kind}"));
        }

        private static void ValidateLookupDisplay(Type type, HashSet<string> propertyNames,
            List<ConventionViolation> violations)
        {
            var lookupDisplay = type.GetCustomAttribute<LookupDisplayAttribute>(true);
            if (null == lookupDisplay) return;

            if (!EntityMetadata.IsLookup(type))
            {
                violations.Add(new ConventionViolation(type, string.Empty,
                    "declares [LookupDisplay], but is not a lookup (ILookup<T>)"));
                return;
            }

            var members = new[] { lookupDisplay.SelectedMember }.Concat(lookupDisplay.ListMembers);
            foreach (var member in members.Distinct(StringComparer.Ordinal))
            {
                if (!propertyNames.Contains(member)) violations.Add(new ConventionViolation(type, string.Empty,
                    $"[LookupDisplay] names {member}, which is not a public property with metadata"));
            }

            foreach (var duplicate in lookupDisplay.ListMembers.GroupBy(m => m, StringComparer.Ordinal)
                .Where(g => g.Count() > 1))
                violations.Add(new ConventionViolation(type, string.Empty,
                    $"[LookupDisplay] lists {duplicate.Key} more than once"));
        }

        #endregion

        #region Helpers

        private static void CheckResources(Type subject, string path, Assembly assembly,
            List<ConventionViolation> violations)
        {
            var error = ResourceResolver.GetConfigurationError(assembly);
            if (null != error) violations.Add(new ConventionViolation(subject, path, error));
        }

        private static bool HasMetadataAttribute(PropertyInfo property)
            => property.IsDefined(typeof(DisplayAttribute), true)
                || property.IsDefined(typeof(DataKindAttribute), true)
                || property.IsDefined(typeof(ListColumnAttribute), true)
                || property.IsDefined(typeof(VisibleWhenAttribute), true)
                || property.IsDefined(typeof(ExcludeFromExportAttribute), true);

        private static bool IsListItemCandidate(Type type)
            => typeof(QueryResultItemBase).IsAssignableFrom(type)
                || (typeof(IDomainObject).IsAssignableFrom(type) && !EntityMetadata.IsLookup(type));

        /// <summary>
        /// Gets whether a class or interface is subject to <see cref="ValidateType"/>: a domain object, a query result,
        /// or a type carrying a metadata attribute on itself, its own properties or its own methods.
        /// </summary>
        /// <param name="type">a class or interface</param>
        public static bool IsMetadataRelevant(Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            if (typeof(IDomainObject).IsAssignableFrom(type) || typeof(QueryResultBase).IsAssignableFrom(type))
                return true;
            if (type.IsDefined(typeof(ClassDescriptionAttribute), false)
                || type.IsDefined(typeof(UseCaseDescriptionAttribute), false)
                || type.IsDefined(typeof(LookupDisplayAttribute), false)) return true;

            const BindingFlags declared = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;
            return type.GetProperties(declared).Any(HasMetadataAttribute)
                || type.GetMethods(declared).Any(m => m.IsDefined(typeof(MethodDescriptionAttribute), false));
        }

        private static int? GetSignificantDigits(PropertyValidationAttribute rule)
        {
            switch (rule)
            {
                case IValueRangePropertyRuleMetadata range: return range.SignificantDigits;
                case INumericRefPropertyRuleMetadata numericRef: return numericRef.SignificantDigits;
                case IRequiredRuleMetadata required: return required.SignificantDigits;
                default: return null;
            }
        }

        #endregion
    }
}
