using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using System;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks that every rule interface the domain types' rule attributes name has an implementation among the checked
    /// types (<see cref="CarmaRules.RulesImplemented"/>).
    /// </summary>
    internal sealed class RulesImplementedRule : IConventionRule
    {
        public string Name => CarmaRules.RulesImplemented;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            var implementations = context.Types
                .Concat(typeof(IDomainObject).Assembly.GetTypes())
                .Where(t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters
                    && typeof(IValidationRule).IsAssignableFrom(t))
                .Distinct()
                .ToList();
            var known = new Dictionary<Type, bool>();
            bool IsImplemented(Type ruleType)
            {
                if (!known.TryGetValue(ruleType, out var result))
                {
                    result = implementations.Any(ruleType.IsAssignableFrom);
                    known.Add(ruleType, result);
                }
                return result;
            }

            var reported = new HashSet<Type>();
            foreach (var type in context.MetadataTypes.Where(t => !t.IsFrameworkType()))
            {
                List<EntityValidationAttribute> entityRules;
                try
                {
                    entityRules = type.GetCustomAttributesWithInheritance<EntityValidationAttribute>();
                }
                catch (Exception)
                {
                    continue;   // reported by Carma.DomainMetadata
                }
                foreach (var rule in entityRules.Where(r => !IsImplemented(r.RuleType) && reported.Add(r.RuleType)))
                    context.Report(this, type, string.Empty, Describe(rule.RuleType));

                foreach (var property in EntityMetadata.GetRelevantProperties(type))
                {
                    List<PropertyValidationAttribute> rules;
                    try
                    {
                        rules = property.GetCustomAttributesWithInheritance<PropertyValidationAttribute>();
                    }
                    catch (Exception)
                    {
                        continue;   // reported by Carma.DomainMetadata
                    }
                    foreach (var rule in rules.Where(r => !IsImplemented(r.RuleType) && reported.Add(r.RuleType)))
                        context.Report(this, type, property, property.Name, Describe(rule.RuleType));
                }
            }
        }

        private static string Describe(Type ruleType)
            => $"uses rule {ruleType.FullName}, which no checked type implements: derive the app's implementation " +
               "(e.g. from the matching CommonRules base) in an assembly that is checked, or the entity fails when it " +
               "is first created";
    }
}
