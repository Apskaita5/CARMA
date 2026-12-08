using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks that the app's validation rule implementations keep no state (<see cref="CarmaRules.StatelessRules"/>).
    /// </summary>
    internal sealed class StatelessRulesRule : IConventionRule
    {
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;


        public string Name => CarmaRules.StatelessRules;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Warning;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types.Where(t => t.IsClass && !t.IsAbstract && !t.IsFrameworkType()
                && typeof(IValidationRule).IsAssignableFrom(t)))
            {
                foreach (var field in type.GetTypeHierarchy(DomainTypes.IsFrameworkType)
                    .SelectMany(t => t.GetFields(Declared)).Where(f => !f.IsLiteral && !f.IsInitOnly))
                {
                    context.Report(this, type, field, field.Name, field.IsStatic
                        ? "is a static field that is not readonly: a rule is shared by every entity, user and thread"
                        : "is an instance field that is not readonly: a rule is shared by every entity, user and " +
                          "thread in its lifetime, so it keeps no state");
                }
            }
        }
    }
}
