using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Metadata declarations that work but do less than they seem to: a required rule that can never fail, a rule
    /// declared twice, a method description that metadata never reads (<see cref="CarmaRules.DomainMetadataHints"/>).
    /// </summary>
    internal sealed class DomainMetadataHintsRule : IConventionRule
    {
        public string Name => CarmaRules.DomainMetadataHints;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Warning;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.MetadataTypes.Where(t => !t.IsEnum))
            {
                try
                {
                    CheckProperties(context, type);
                    CheckMethods(context, type);
                    CheckEntityRules(context, type);
                }
                catch (Exception)
                {
                    // an attribute that cannot be created: reported by Carma.DomainMetadata
                }
            }
        }

        private void CheckProperties(ConventionContext context, Type type)
        {
            foreach (var property in EntityMetadata.GetRelevantProperties(type))
            {
                var rules = property.GetCustomAttributesWithInheritance<PropertyValidationAttribute>();

                foreach (var required in rules.OfType<IRequiredRuleMetadata>())
                {
                    var neverFails = GetNeverFailingType(property.PropertyType, required.IsKeyReference);
                    if (null != neverFails) context.Report(this, type, property, property.Name,
                        $"[{DomainConventions.GetRuleName((PropertyValidationAttribute)required)}] can never fail on a " +
                        $"non-nullable {neverFails}: make the property nullable, or use a range or sanity rule");
                }

                // an attribute that may be declared once only (AllowMultiple = false) can be there twice only by being
                // declared again on an interface or a base class; one that allows multiples may be meant twice
                foreach (var duplicate in rules.GroupBy(r => r.GetType())
                    .Where(g => g.Count() > 1 && !AllowsMultiple(g.Key)))
                    context.Report(this, type, property, property.Name,
                        $"carries [{DomainConventions.GetRuleName(duplicate.First())}] {duplicate.Count()} times, " +
                        "declared again on an interface or a base class: every one runs, keep one");
            }
        }

        private void CheckMethods(ConventionContext context, Type type)
        {
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
                | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            foreach (var method in type.GetMethods(all)
                .Where(m => (!m.IsPublic || m.IsStatic) && m.IsDefined(typeof(MethodDescriptionAttribute), false)))
                context.Report(this, type, method, method.Name,
                    $"[MethodDescription] on a {(method.IsStatic ? "static" : "non-public")} method, which metadata " +
                    "never reads (public instance methods only)");
        }

        // an entity rule that lists no related properties runs again on every property change
        private void CheckEntityRules(ConventionContext context, Type type)
        {
            foreach (var rule in type.GetCustomAttributesWithInheritance<EntityValidationAttribute>()
                .Where(r => r.DependsOnAnyProperty))
                context.Report(this, type, string.Empty,
                    $"[{DomainConventions.GetRuleName(rule)}] declares no RelatedProperties: the rule runs again on " +
                    "every property change (every keystroke of a bound GUI); list the properties it reads");
        }

        private static bool AllowsMultiple(Type attributeType)
            => attributeType.GetCustomAttribute<AttributeUsageAttribute>(true)?.AllowMultiple ?? false;

        /// <summary>
        /// Gets the name of a value type the required rule can never fail on (every value is meaningful); null if it
        /// can fail.
        /// </summary>
        private static string GetNeverFailingType(Type type, bool isKeyReference)
        {
            if (!type.IsValueType || null != Nullable.GetUnderlyingType(type)) return null;

            if (type == typeof(bool)) return "bool";
            if (type.IsEnum) return $"enum ({type.Name})";
            if (type == typeof(Guid) && !isKeyReference) return "Guid (not a key reference)";
            if (type == typeof(TimeSpan)) return "TimeSpan";
            if (type == typeof(DateTimeOffset)) return "DateTimeOffset";
            if (type == typeof(char)) return "char";

            return null;
        }
    }
}
