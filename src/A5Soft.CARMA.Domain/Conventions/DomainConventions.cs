using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions.Rules;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// Checks the conventions of the metadata declarations of a single domain type or enum: declarations that compile
    /// but would fail or mislead later. Used at run time by the default metadata provider (every type and enum is
    /// checked once, when its metadata is built, which throws on a violation), and in unit tests by the rule
    /// <see cref="CarmaRules.DomainMetadata"/>: over a domain-only assembly through <see cref="Validate(Assembly, ConventionOptions)"/>, over any
    /// assembly through <c>A5Soft.CARMA.Application.Conventions.CarmaConventions</c>, which adds the application's
    /// rules (resources, use cases, services etc.).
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

        #region Rules

        /// <summary>
        /// Gets the domain layer's built-in rules: <see cref="CarmaRules.DomainMetadata"/>,
        /// <see cref="CarmaRules.NoStaticDomainState"/>, <see cref="CarmaRules.ChildFields"/>,
        /// <see cref="CarmaRules.DomainObjectShape"/>, <see cref="CarmaRules.TrackedSetters"/> and
        /// <see cref="CarmaRules.ReadOnlyShape"/>.
        /// </summary>
        public static IReadOnlyList<IConventionRule> Rules { get; } = new IConventionRule[]
        {
            new DomainMetadataRule(), new NoStaticDomainStateRule(), new ChildFieldsRule(), new DomainObjectShapeRule(),
            new TrackedSettersRule(), new ReadOnlyShapeRule()
        };

        /// <summary>
        /// Checks a domain-only assembly against the domain rules (<see cref="Rules"/>), the options' own rules and those
        /// it declares (<see cref="ConventionRuleAttribute"/>), as in unit tests. An assembly with application types (use cases, services) is checked by
        /// <c>A5Soft.CARMA.Application.Conventions.CarmaConventions.Validate</c> instead, which runs these rules too.
        /// </summary>
        /// <param name="assembly">the assembly</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="InvalidOperationException">two rules have the same name, or a security rule is disabled;
        /// or some types of the assembly cannot be loaded</exception>
        public static ConventionReport Validate(Assembly assembly, ConventionOptions options = null)
        {
            if (null == assembly) throw new ArgumentNullException(nameof(assembly));
            return Validate(new[] { assembly }, options);
        }

        /// <summary>
        /// Checks domain-only assemblies together against the domain rules (<see cref="Rules"/>), the options' own
        /// rules and those the assemblies declare (<see cref="FindRules"/>), as in unit tests (see
        /// <see cref="Validate(Assembly, ConventionOptions)"/>).
        /// </summary>
        /// <param name="assemblies">the assemblies (duplicates are checked once)</param>
        /// <param name="options">the options of the run; null for the defaults</param>
        /// <returns>the violations found</returns>
        /// <exception cref="ArgumentException">no assembly is given</exception>
        /// <exception cref="InvalidOperationException">two rules have the same name, a security rule is disabled, or a
        /// rule declared is not valid; or some types of an assembly cannot be loaded</exception>
        public static ConventionReport Validate(IEnumerable<Assembly> assemblies, ConventionOptions options = null)
        {
            options = options ?? new ConventionOptions();
            var context = ConventionContext.For(assemblies, options);
            var declared = FindRules(context.Assemblies);
            return Run(context.Description, context,
                options.Select(Rules, ConventionScope.UnitTest, declared), declared);
        }

        /// <summary>
        /// Finds the rules the assemblies declare (<see cref="ConventionRuleAttribute"/>) and creates one instance of
        /// each.
        /// </summary>
        /// <param name="assemblies">the assemblies</param>
        /// <returns>the rules, in the assemblies' and their types' order</returns>
        /// <exception cref="InvalidOperationException">a class marked as a rule is not a concrete
        /// <see cref="IConventionRule"/> with a public parameterless constructor, or cannot be created; or some types of
        /// an assembly cannot be loaded</exception>
        public static IReadOnlyList<IConventionRule> FindRules(IEnumerable<Assembly> assemblies)
        {
            if (null == assemblies) throw new ArgumentNullException(nameof(assemblies));

            var result = new List<IConventionRule>();
            var errors = new List<string>();
            foreach (var assembly in assemblies.Where(a => null != a).Distinct())
            {
                foreach (var type in ConventionContext.GetTypes(assembly)
                    .Where(t => t.IsDefined(typeof(ConventionRuleAttribute), false)))
                {
                    if (type.IsAbstract || type.ContainsGenericParameters || !typeof(IConventionRule).IsAssignableFrom(type)
                        || null == type.GetConstructor(Type.EmptyTypes))
                    {
                        errors.Add($"{type.FullName} is marked [ConventionRule], but is not a concrete " +
                            $"{nameof(IConventionRule)} with a public parameterless constructor");
                        continue;
                    }

                    try
                    {
                        result.Add((IConventionRule)Activator.CreateInstance(type));
                    }
                    catch (TargetInvocationException ex)
                    {
                        errors.Add($"{type.FullName} cannot be created: {(ex.InnerException ?? ex).Message}");
                    }
                }
            }

            if (errors.Count > 0) throw new InvalidOperationException(
                $"Convention rules cannot be found: {string.Join("; ", errors)}.");
            return result;
        }

        /// <summary>
        /// Runs rules over a context, each in turn, and reports their violations of the options' least severity, and
        /// those suppressed. A rule that throws is reported as its own violation, so that one faulty rule does not hide
        /// the others. In unit tests, the suppressions are checked afterwards (<see cref="CarmaRules.UnusedSuppression"/>;
        /// a plugin's suppression of a security rule).
        /// </summary>
        /// <param name="subject">what is checked, for the messages (e.g. <see cref="ConventionContext.Description"/>)</param>
        /// <param name="context">the context</param>
        /// <param name="rules">the rules</param>
        /// <param name="declared">the rules known to the run but not run, e.g. those the assemblies declare for another
        /// scope (<see cref="FindRules"/>), so that a suppression of one is not taken as naming no known rule; null for
        /// none</param>
        public static ConventionReport Run(string subject, ConventionContext context, IEnumerable<IConventionRule> rules,
            IEnumerable<IConventionRule> declared = null)
        {
            if (null == context) throw new ArgumentNullException(nameof(context));
            if (null == rules) throw new ArgumentNullException(nameof(rules));

            var ran = new List<string>();
            foreach (var rule in rules.Where(r => null != r))
            {
                ran.Add(rule.Name);
                try
                {
                    rule.Check(context);
                }
                catch (Exception ex)
                {
                    context.Report(rule, rule.GetType(), string.Empty,
                        $"the rule failed: {ex.GetType().Name}: {ex.Message}");
                }
            }

            context.CheckSuppressions(ran, (declared ?? Enumerable.Empty<IConventionRule>())
                .Where(r => null != r).Select(r => r.Name));

            return new ConventionReport(subject,
                context.Violations.Where(v => v.Severity <= context.Options.MinimumSeverity), context.Suppressed);
        }

        #endregion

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
            if (null != classDescription) CheckResources(type, null, string.Empty, classDeclaredOn.Assembly, violations);
            if (ambiguousClassDescriptions.Count > 0) violations.Add(new ConventionViolation(type, string.Empty,
                "inherits [ClassDescription] from unrelated interfaces " +
                $"({string.Join(", ", ambiguousClassDescriptions.Select(t => t.Name))}): declare its own"));

            var useCaseDescription = UseCaseMetadata.FindDescription(type, out var useCaseDeclaredOn,
                out var ambiguousUseCaseDescriptions);
            if (null != useCaseDescription) CheckResources(type, null, string.Empty, useCaseDeclaredOn.Assembly, violations);
            if (ambiguousUseCaseDescriptions.Count > 0) violations.Add(new ConventionViolation(type, string.Empty,
                "inherits [UseCaseDescription] from unrelated interfaces " +
                $"({string.Join(", ", ambiguousUseCaseDescriptions.Select(t => t.Name))}): declare its own"));

            foreach (var method in type.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .Where(m => m.IsDefined(typeof(MethodDescriptionAttribute), true)))
                CheckResources(type, method, method.Name, (method.DeclaringType ?? type).Assembly, violations);

            var properties = EntityMetadata.GetRelevantProperties(type);
            var propertyNames = new HashSet<string>(properties.Select(p => p.Name), StringComparer.Ordinal);

            ValidateLookupDisplay(type, propertyNames, violations);

            foreach (var property in properties) ValidateProperty(type, property, violations);

            foreach (var ignored in type.GetPublicProperties(p => !propertyNames.Contains(p.Name)))
            {
                if (HasMetadataAttribute(ignored)) violations.Add(new ConventionViolation(type, ignored, ignored.Name,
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
                CheckResources(enumType, null, string.Empty, enumType.Assembly, violations);

            // every bit of a [Flags] enum is a value of its own, so that each can be shown and set, and the values the
            // metadata shows are the values the setters accept
            var info = enumType.GetEnumInfo();
            if (info.IsFlags && 0 != info.UndeclaredBits) violations.Add(new ConventionViolation(enumType, string.Empty,
                $"is [Flags], but bits 0x{info.UndeclaredBits:X} are only in combined values: declare each bit as a value " +
                "of its own"));

            return violations;
        }

        private static void ValidateProperty(Type type, PropertyInfo property, List<ConventionViolation> violations)
        {
            var path = property.Name;

            if (property.GetCustomAttributes(true).Any(a => a.GetType().FullName == ForeignDisplayAttribute))
                violations.Add(new ConventionViolation(type, property, path, "carries System.ComponentModel.DataAnnotations." +
                    "DisplayAttribute, which CARMA ignores: use A5Soft.CARMA.Domain.Metadata.DataAnnotations.DisplayAttribute"));

            var display = property.GetCustomAttributeWithInheritance<DisplayAttribute>(out var displayDeclaredOn);
            if (null != display)
                CheckResources(type, property, path, (displayDeclaredOn.DeclaringType ?? property.DeclaringType).Assembly,
                    violations);

            var dataKind = property.GetCustomAttributeWithInheritance<DataKindAttribute>();
            var kind = dataKind?.Kind ?? DataKindExtensions.InferFrom(property.PropertyType);
            if (null != dataKind) ValidateDataKind(type, property, dataKind, violations);

            var listColumn = property.GetCustomAttributeWithInheritance<ListColumnAttribute>();
            if (null != listColumn) ValidateListColumn(type, property, kind, listColumn, violations);

            var visibleWhen = property.GetCustomAttributeWithInheritance<VisibleWhenAttribute>();
            if (null != visibleWhen)
            {
                var condition = type.FindProperty(visibleWhen.ConditionProperty);
                if (null == condition) violations.Add(new ConventionViolation(type, property, path,
                    $"[VisibleWhen] names {visibleWhen.ConditionProperty}, which is not an instance property of the entity"));
                else if (condition.PropertyType != typeof(bool)) violations.Add(new ConventionViolation(type, property, path,
                    $"[VisibleWhen] names {condition.Name}, which is not of type bool"));
                else if (condition.Name == property.Name) violations.Add(new ConventionViolation(type, property, path,
                    "[VisibleWhen] names the property itself"));
            }

            List<PropertyValidationAttribute> rules;
            try
            {
                rules = property.GetCustomAttributesWithInheritance<PropertyValidationAttribute>();
            }
            catch (Exception ex)
            {
                violations.Add(new ConventionViolation(type, property, path,
                    $"has an invalid validation attribute: {(ex.InnerException ?? ex).Message}"));
                return;
            }

            if (kind != DataKind.Lookup && kind != DataKind.Enum)
            {
                foreach (var rule in rules.Where(r => typeof(IAllowedValuesRule).IsAssignableFrom(r.RuleType)))
                    violations.Add(new ConventionViolation(type, property, path, $"has an allowed values rule " +
                        $"({rule.RuleType.Name}), but is neither a lookup nor an enum"));
            }

            if (null != dataKind?.RoundOrder)
            {
                var expected = System.Math.Min(dataKind.RoundOrder.Value, DataKindExtensions.MaxDoubleRoundOrder);
                foreach (var rule in rules)
                {
                    var digits = GetSignificantDigits(rule);
                    if (null != digits && digits.Value != expected) violations.Add(new ConventionViolation(type, property, path,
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
                violations.Add(new ConventionViolation(type, property, path, $"declares data kind {dataKind.Kind}, " +
                    $"which is not compatible with its type {property.PropertyType.Name}"));

            if (null != dataKind.RoundOrder)
            {
                if (!dataKind.Kind.SupportsRoundOrder())
                    violations.Add(new ConventionViolation(type, property, path,
                        $"declares a round order, which is not applicable to data kind {dataKind.Kind}"));
                else
                {
                    var max = DataKindExtensions.GetMaxRoundOrder(property.PropertyType);
                    if (dataKind.RoundOrder < 0 || dataKind.RoundOrder > max)
                        violations.Add(new ConventionViolation(type, property, path,
                            $"declares round order {dataKind.RoundOrder}, out of range 0..{max}"));
                }
            }

            if (dataKind.Lines < 0)
                violations.Add(new ConventionViolation(type, property, path, "declares a negative line count"));
            else if (dataKind.Lines > 0 && !dataKind.Kind.SupportsLines())
                violations.Add(new ConventionViolation(type, property, path,
                    $"declares a line count, which is not applicable to data kind {dataKind.Kind}"));
        }

        private static void ValidateListColumn(Type type, PropertyInfo property, DataKind kind,
            ListColumnAttribute listColumn, List<ConventionViolation> violations)
        {
            var path = property.Name;

            if (!IsListItemCandidate(type)) violations.Add(new ConventionViolation(type, property, path, "declares [ListColumn], " +
                "but the type is not a list item (a query result item or a child domain object)"));

            var notApplicable = listColumn.Operations & ~kind.GetApplicableListOperations();
            if (notApplicable != ListOperations.None)
                violations.Add(new ConventionViolation(type, property, path,
                    $"declares list operations {notApplicable}, which are not applicable to data kind {kind}"));

            if (!kind.SupportsSummary(listColumn.Summary))
                violations.Add(new ConventionViolation(type, property, path,
                    $"declares summary {listColumn.Summary}, which is not applicable to data kind {kind}"));
        }

        private static void ValidateLookupDisplay(Type type, HashSet<string> propertyNames,
            List<ConventionViolation> violations)
        {
            var lookupDisplay = type.GetCustomAttribute<LookupDisplayAttribute>(true);
            if (null == lookupDisplay) return;

            if (!type.IsLookup())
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

        private static void CheckResources(Type subject, MemberInfo member, string path, Assembly assembly,
            List<ConventionViolation> violations)
        {
            var error = ResourceResolver.GetConfigurationError(assembly);
            if (null != error) violations.Add(new ConventionViolation(subject, member, path, error));
        }

        private static bool HasMetadataAttribute(PropertyInfo property)
            => property.IsDefined(typeof(DisplayAttribute), true)
                || property.IsDefined(typeof(DataKindAttribute), true)
                || property.IsDefined(typeof(ListColumnAttribute), true)
                || property.IsDefined(typeof(VisibleWhenAttribute), true)
                || property.IsDefined(typeof(ExcludeFromExportAttribute), true);

        private static bool IsListItemCandidate(Type type)
            => typeof(QueryResultItemBase).IsAssignableFrom(type)
                || (typeof(IDomainObject).IsAssignableFrom(type) && !type.IsLookup());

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
