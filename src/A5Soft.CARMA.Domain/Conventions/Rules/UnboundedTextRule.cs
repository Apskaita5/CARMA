using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;
using System.Linq;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks that the settable string properties of domain objects have a length limit
    /// (<see cref="CarmaRules.UnboundedText"/>).
    /// </summary>
    internal sealed class UnboundedTextRule : IConventionRule
    {
        public string Name => CarmaRules.UnboundedText;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Warning;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.MetadataTypes.Where(t => t.IsClass && t.IsDomainObject()))
            {
                foreach (var property in EntityMetadata.GetRelevantProperties(type).Where(p =>
                    p.PropertyType == typeof(string) && null != p.GetSetMethod(false)))
                {
                    bool limited;
                    try
                    {
                        limited = property.GetCustomAttributesWithInheritance<PropertyValidationAttribute>()
                            .Any(r => typeof(IMaxLengthRule).IsAssignableFrom(r.RuleType)
                                || typeof(IExactLengthRule).IsAssignableFrom(r.RuleType));
                    }
                    catch (Exception)
                    {
                        continue;   // reported by Carma.DomainMetadata
                    }

                    if (!limited) context.Report(this, type, property, property.Name, "is a settable string without " +
                        "[MaxLength] or [ExactLength]: a value longer than the storage holds fails only when saved");
                }
            }
        }
    }
}
