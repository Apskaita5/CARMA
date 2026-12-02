using A5Soft.CARMA.Domain.Reflection;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks that domain state types hold no shared mutable state (<see cref="CarmaRules.NoStaticDomainState"/>).
    /// </summary>
    internal sealed class NoStaticDomainStateRule : IConventionRule
    {
        private const BindingFlags DeclaredStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
            | BindingFlags.DeclaredOnly;


        public string Name => CarmaRules.NoStaticDomainState;

        public ConventionScope Scope => ConventionScope.Both;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types.Where(t => t.IsClass && t.IsDomainStateType()))
            {
                foreach (var field in type.GetFields(DeclaredStatic).Where(f => !f.IsLiteral))
                {
                    if (!field.IsInitOnly) context.Report(this, type, field, field.Name, "is a static field that is " +
                        "not readonly: it is shared by every user and tenant on a server");
                    else if (!field.FieldType.IsImmutable()) context.Report(this, type, field, field.Name,
                        $"is a static field of a mutable type ({field.FieldType.Name}): its content is shared by every " +
                        "user and tenant on a server");
                }
            }
        }
    }
}
