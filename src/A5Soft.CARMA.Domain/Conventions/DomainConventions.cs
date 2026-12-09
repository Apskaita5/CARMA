using System;
using System.Collections;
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
    /// <para>Checked per type (<see cref="ValidateType(System.Type)"/>, <see cref="ValidateEnum"/>):</para>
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
    /// <item>a common rule only on a property of a type it handles (string rules on strings, date rules on dates,
    /// numeric rules on numbers, the item count on a child list); a property a rule names (a reference property, the
    /// person and country properties) is a property with metadata of a type the rule handles, the reference property
    /// of a comparison of the same type as the property; an <see cref="IRuleMetadata.EnabledProperty"/> is a bool
    /// property with metadata;</item>
    /// <item>a key reference (<c>IsKeyReference</c>) only on a property of a key type: string, Guid, an integral
    /// number, a lookup or an identity (nullable included);</item>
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
        /// <see cref="CarmaRules.DomainMetadataHints"/>, <see cref="CarmaRules.RulesImplemented"/>,
        /// <see cref="CarmaRules.StatelessRules"/>,
        /// <see cref="CarmaRules.UnboundedText"/>, <see cref="CarmaRules.NoStaticDomainState"/>,
        /// <see cref="CarmaRules.ChildFields"/>, <see cref="CarmaRules.DomainObjectShape"/>,
        /// <see cref="CarmaRules.TrackedSetters"/> and <see cref="CarmaRules.ReadOnlyShape"/>.
        /// </summary>
        public static IReadOnlyList<IConventionRule> Rules { get; } = new IConventionRule[]
        {
            new DomainMetadataRule(), new DomainMetadataHintsRule(), new RulesImplementedRule(),
            new StatelessRulesRule(), new UnboundedTextRule(), new NoStaticDomainStateRule(), new ChildFieldsRule(),
            new DomainObjectShapeRule(), new TrackedSettersRule(), new ReadOnlyShapeRule()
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
        public static IReadOnlyList<ConventionViolation> ValidateType(Type type) => ValidateType(type, null);

        // checkedElsewhere: a base class or base interface checked on its own (in the same unit test run), whose
        // property shapes are reported there and not again for every derived type
        internal static IReadOnlyList<ConventionViolation> ValidateType(Type type, Func<Type, bool> checkedElsewhere)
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
                CheckResources(type, method, method.Name, (method.FindAttributeDeclaringMethod<MethodDescriptionAttribute>()
                    ?.DeclaringType ?? method.DeclaringType ?? type).Assembly, violations);

            var properties = EntityMetadata.GetRelevantProperties(type);
            var propertyNames = new HashSet<string>(properties.Select(p => p.Name), StringComparer.Ordinal);

            ValidateLookupDisplay(type, propertyNames, violations);

            foreach (var property in properties) ValidateProperty(type, property, propertyNames, violations);

            foreach (var ignored in type.GetPublicProperties(p => !propertyNames.Contains(p.Name)))
            {
                if (HasMetadataAttribute(ignored)) violations.Add(new ConventionViolation(type, ignored, ignored.Name,
                    "is ignored by metadata ([IgnorePropertyMetadata]), so its metadata attributes have no effect"));
            }

            ValidateMemberShapes(type, checkedElsewhere, violations);
            ValidateEntityRules(type, propertyNames, violations);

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

        private static void ValidateProperty(Type type, PropertyInfo property, HashSet<string> propertyNames,
            List<ConventionViolation> violations)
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

            foreach (var rule in rules) ValidateRuleApplicability(type, property, rule, propertyNames, violations);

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

        /// <summary>
        /// A common rule on a property of a type it handles, naming fit properties: what would otherwise throw (or
        /// silently never fail) when the rule runs.
        /// </summary>
        private static void ValidateRuleApplicability(Type type, PropertyInfo property, PropertyValidationAttribute rule,
            HashSet<string> propertyNames, List<ConventionViolation> violations)
        {
            var path = property.Name;
            var ruleName = GetRuleName(rule);
            var ruleType = rule.RuleType;
            var propertyType = property.PropertyType;
            var underlying = propertyType.UnwrapNullable();

            void Add(string message) => violations.Add(new ConventionViolation(type, property, path,
                $"[{ruleName}] {message}"));

            // a named property: one with metadata (the rules read values through it)
            PropertyInfo Named(string role, string name)
            {
                name = name?.Trim();
                var found = name.IsNullOrWhiteSpace() ? null : type.FindProperty(name);
                if (null == found || !propertyNames.Contains(name))
                {
                    Add($"names {role} {name}, which is not a property of the type with metadata");
                    return null;
                }
                if (found.Name == property.Name)
                {
                    Add($"names the property itself as the {role}");
                    return null;
                }
                return found;
            }

            if (!rule.EnabledProperty.IsNullOrWhiteSpace())
            {
                var enabled = Named("EnabledProperty", rule.EnabledProperty);
                if (null != enabled && enabled.PropertyType != typeof(bool))
                    Add($"names EnabledProperty {enabled.Name}, which is not of type bool");
            }

            foreach (var related in (rule.RelatedProperties ?? Array.Empty<string>())
                .Where(p => !p.IsNullOrWhiteSpace()).Distinct(StringComparer.Ordinal))
                Named("related property", related);

            if (Is(ruleType, typeof(IMaxLengthRule), typeof(IMinLengthRule), typeof(IExactLengthRule),
                typeof(IEmailAddressRule), typeof(IUrlRule), typeof(IFileExtensionRule), typeof(IIbanRule),
                typeof(IPhoneNumberRule), typeof(INationalIdRule), typeof(IVatIdRule)) && propertyType != typeof(string))
                Add($"applies to string properties only, not {propertyType.Name}");
            else if (Is(ruleType, typeof(IDateSanityRule)) && underlying != typeof(DateTime))
                Add($"applies to DateTime properties only, not {propertyType.Name}");
            else if (Is(ruleType, typeof(IMaxFileSizeRule)) && underlying != typeof(int) && underlying != typeof(long))
                Add($"applies to int or long properties only, not {propertyType.Name}");
            else if (Is(ruleType, typeof(IMinValueRule), typeof(IMaxValueRule)) && !ValueHelpers.IsNumeric(underlying))
                Add($"applies to numeric properties only, not {propertyType.Name}");
            else if (Is(ruleType, typeof(IItemCountRule)) && !IsChildList(propertyType))
                Add($"applies to child list properties only, not {propertyType.Name}");
            else if (Is(ruleType, typeof(ISamePeriodRule)) && !ValueHelpers.IsDate(underlying))
                Add($"applies to DateTime or DateTimeOffset properties only, not {propertyType.Name}");
            else if (Is(ruleType, typeof(IGreaterThanRule), typeof(ILessThanRule))
                && !ValueHelpers.IsNumeric(underlying) && !ValueHelpers.IsDate(underlying))
                Add($"compares by order, which {propertyType.Name} has not: use a number or a date");

            PropertyInfo reference = null;
            if (rule is IRefPropertyRuleMetadata refRule && Is(ruleType, typeof(IGreaterThanRule), typeof(ILessThanRule),
                typeof(IEqualToRule), typeof(IAtLeastOneRequiredRule), typeof(INotBothSetRule), typeof(ISamePeriodRule)))
            {
                reference = Named("reference property", refRule.ReferenceProperty);
                if (null != reference && Is(ruleType, typeof(IGreaterThanRule), typeof(ILessThanRule), typeof(IEqualToRule),
                    typeof(ISamePeriodRule)) && reference.PropertyType.UnwrapNullable() != underlying)
                    Add($"compares with {reference.Name} ({reference.PropertyType.Name}), which is not of the same type " +
                        $"as the property ({propertyType.Name})");
            }

            if (rule is INationalIdRuleMetadata nationalId)
            {
                var person = Named("person property", nationalId.PersonProperty);
                if (null != person && person.PropertyType.UnwrapNullable() != typeof(bool))
                    Add($"names person property {person.Name}, which is not of type bool");
                var country = Named("country property", nationalId.CountryProperty);
                if (null != country && country.PropertyType != typeof(string))
                    Add($"names country property {country.Name}, which is not of type string");
            }

            if (rule is IVatIdRuleMetadata vatId && !vatId.CountryProperty.IsNullOrWhiteSpace())
            {
                var country = Named("country property", vatId.CountryProperty);
                if (null != country && country.PropertyType != typeof(string))
                    Add($"names country property {country.Name}, which is not of type string");
            }

            if (IsKeyReference(rule))
            {
                if (!ValueHelpers.IsSupportedKeyType(propertyType))
                    Add($"is a key reference, but {propertyType.Name} is not a key type (string, Guid, an integral " +
                        "number, a lookup or an identity)");
                if (null != reference && !ValueHelpers.IsSupportedKeyType(reference.PropertyType))
                    Add($"is a key reference, but {reference.Name} ({reference.PropertyType.Name}) is not of a key type");
            }
        }

        /// <summary>
        /// No write-only properties (a setter without a public getter: use a method), no hidden properties or methods (a
        /// public property, or a public instance method of the same parameters, declared again with <c>new</c>, by a
        /// class or an interface; the members of the framework's base classes and of object included): they break
        /// metadata, and a lookup of the member by name.
        /// </summary>
        private static void ValidateMemberShapes(Type type, Func<Type, bool> checkedElsewhere,
            List<ConventionViolation> violations)
        {
            const BindingFlags declaredPublic = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;

            // every level the type's metadata reads, its base classes or base interfaces included: they may not be
            // checked themselves (another assembly, an abstract base whose metadata is never built)
            var levels = type.IsInterface
                ? new[] { type }.Concat(type.GetInterfaces()).Where(t => t == type || !t.IsFrameworkType())
                : type.GetTypeHierarchy(DomainTypes.IsFrameworkType);

            foreach (var level in levels.Where(l => l == type || null == checkedElsewhere || !checkedElsewhere(l)))
            {
                var declaredBy = level == type ? string.Empty : $" (declared by {level.Name})";

                foreach (var property in level.GetProperties(declaredPublic)
                    .Where(p => p.GetIndexParameters().Length < 1))
                {
                    if (null == property.GetGetMethod(false)) violations.Add(new ConventionViolation(type, property,
                        property.Name, $"has a public setter but no public getter{declaredBy}: use a method to pass " +
                        "a value in"));

                    var hidden = GetHiddenProperty(level, property);
                    if (null != hidden) violations.Add(new ConventionViolation(type, property, property.Name,
                        $"hides {hidden.DeclaringType?.Name}.{hidden.Name} with new{declaredBy}: rename it, or " +
                        "override a virtual property"));
                }

                // accessors are the properties' (above); operators are static, explicit implementations not public
                foreach (var method in level.GetMethods(declaredPublic).Where(m => !m.IsSpecialName))
                {
                    var hidden = GetHiddenMethod(level, method);
                    if (null != hidden) violations.Add(new ConventionViolation(type, method, method.Name,
                        $"hides {hidden.DeclaringType?.Name}.{hidden.Name} with new{declaredBy}: rename it, or " +
                        "override a virtual method"));
                }
            }
        }

        // the base class or base interface method of the same name, generic arity and parameter types that a method does
        // not override
        private static MethodInfo GetHiddenMethod(Type type, MethodInfo method)
        {
            const BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance;

            IEnumerable<MethodInfo> candidates;
            if (type.IsInterface)
                candidates = type.GetInterfaces().SelectMany(i => i.GetMethods(publicInstance | BindingFlags.DeclaredOnly));
            else
            {
                if (null == type.BaseType) return null;
                if (method.GetBaseDefinition().DeclaringType != type) return null;   // an override
                candidates = type.BaseType.GetMethods(publicInstance);
            }

            return candidates.FirstOrDefault(c => !c.IsSpecialName && HasSameSignature(c, method));
        }

        private static bool HasSameSignature(MethodInfo first, MethodInfo second)
        {
            if (first.Name != second.Name) return false;
            if (first.IsGenericMethod != second.IsGenericMethod) return false;
            if (first.IsGenericMethod
                && first.GetGenericArguments().Length != second.GetGenericArguments().Length) return false;

            var firstParameters = first.GetParameters();
            var secondParameters = second.GetParameters();
            if (firstParameters.Length != secondParameters.Length) return false;

            for (var i = 0; i < firstParameters.Length; i++)
            {
                if (!IsSameParameterType(firstParameters[i].ParameterType, secondParameters[i].ParameterType)) return false;
            }
            return true;
        }

        // a method's own type parameters compared by position (each method has its own), any other type as is
        private static bool IsSameParameterType(Type first, Type second)
        {
            if (first.IsGenericParameter || second.IsGenericParameter)
            {
                if (!first.IsGenericParameter || !second.IsGenericParameter) return false;
                var firstOfMethod = null != first.DeclaringMethod;
                if (firstOfMethod != (null != second.DeclaringMethod)) return false;
                return firstOfMethod
                    ? first.GenericParameterPosition == second.GenericParameterPosition
                    : first == second;
            }

            if (first.HasElementType || second.HasElementType)
            {
                return first.HasElementType && second.HasElementType
                    && first.IsArray == second.IsArray && first.IsByRef == second.IsByRef
                    && first.IsPointer == second.IsPointer
                    && (!first.IsArray || first.GetArrayRank() == second.GetArrayRank())
                    && IsSameParameterType(first.GetElementType(), second.GetElementType());
            }

            if (first.IsGenericType && second.IsGenericType && (first.ContainsGenericParameters
                || second.ContainsGenericParameters))
            {
                var firstArguments = first.GetGenericArguments();
                var secondArguments = second.GetGenericArguments();
                return first.GetGenericTypeDefinition() == second.GetGenericTypeDefinition()
                    && firstArguments.Length == secondArguments.Length
                    && firstArguments.Zip(secondArguments, IsSameParameterType).All(same => same);
            }

            return first == second;
        }

        // the base class or base interface property of the same name that a property does not override
        private static PropertyInfo GetHiddenProperty(Type type, PropertyInfo property)
        {
            if (type.IsInterface)
                return type.GetInterfaces().SelectMany(i => i.GetProperties(BindingFlags.Public | BindingFlags.Instance
                    | BindingFlags.DeclaredOnly)).FirstOrDefault(p => p.Name == property.Name);

            if (null == type.BaseType) return null;
            var accessor = property.GetGetMethod(true) ?? property.GetSetMethod(true);
            if (null != accessor && accessor.GetBaseDefinition().DeclaringType != type) return null;   // an override

            return type.BaseType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(p => p.Name == property.Name);
        }

        /// <summary>
        /// The properties an entity rule names (enabled, related) are properties with metadata; the enabled one a bool.
        /// </summary>
        private static void ValidateEntityRules(Type type, HashSet<string> propertyNames,
            List<ConventionViolation> violations)
        {
            List<EntityValidationAttribute> rules;
            try
            {
                rules = type.GetCustomAttributesWithInheritance<EntityValidationAttribute>();
            }
            catch (Exception ex)
            {
                violations.Add(new ConventionViolation(type, string.Empty,
                    $"has an invalid entity validation attribute: {(ex.InnerException ?? ex).Message}"));
                return;
            }

            foreach (var rule in rules)
            {
                var ruleName = GetRuleName(rule);

                if (!rule.EnabledProperty.IsNullOrWhiteSpace())
                {
                    var name = rule.EnabledProperty.Trim();
                    var enabled = type.FindProperty(name);
                    if (null == enabled || !propertyNames.Contains(name)) violations.Add(new ConventionViolation(type,
                        string.Empty, $"[{ruleName}] names EnabledProperty {name}, which is not a property of the type " +
                        "with metadata"));
                    else if (enabled.PropertyType != typeof(bool)) violations.Add(new ConventionViolation(type,
                        string.Empty, $"[{ruleName}] names EnabledProperty {name}, which is not of type bool"));
                }

                foreach (var related in (rule.RelatedProperties ?? Array.Empty<string>())
                    .Where(p => !p.IsNullOrWhiteSpace()).Select(p => p.Trim()))
                {
                    if (!propertyNames.Contains(related)) violations.Add(new ConventionViolation(type, string.Empty,
                        $"[{ruleName}] names related property {related}, which is not a property of the type with " +
                        "metadata"));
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
        /// Gets whether a class or interface is subject to <see cref="ValidateType(Type)"/>: a domain object, a query result,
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

        private static bool Is(Type ruleType, params Type[] ruleInterfaces)
            => ruleInterfaces.Any(i => i.IsAssignableFrom(ruleType));

        private static bool IsKeyReference(PropertyValidationAttribute rule)
        {
            switch (rule)
            {
                case IRequiredRuleMetadata required: return required.IsKeyReference;
                case IAtLeastOneRequiredRuleMetadata atLeastOne: return atLeastOne.IsKeyReference;
                case INotBothSetRuleMetadata notBoth: return notBoth.IsKeyReference;
                default: return false;
            }
        }

        // a domain list of children; counted as such when its type is a stateful collection
        private static bool IsChildList(Type type)
        {
            for (var t = type; null != t && t != typeof(object); t = t.BaseType)
            {
                if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(DomainBindingList<>)) return true;
            }

            return typeof(ITrackState).IsAssignableFrom(type) && typeof(IEnumerable).IsAssignableFrom(type);
        }

        internal static string GetRuleName(Attribute rule)
        {
            var name = rule.GetType().Name;
            return name.EndsWith("Attribute", StringComparison.Ordinal) ? name.Substring(0, name.Length - 9) : name;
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
