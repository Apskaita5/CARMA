using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions
{
    /// <summary>
    /// The base of a convention rule over the application layer (<see cref="ApplicationConventionContext"/>): the
    /// framework's built-in rules and an app's own.
    /// </summary>
    /// <remarks>
    /// Over a domain-only context (<see cref="Domain.Conventions.DomainConventions.Validate(System.Reflection.Assembly,
    /// ConventionOptions)"/>) the rule does not apply and reports nothing.
    /// </remarks>
    public abstract class ApplicationConventionRule : IConventionRule
    {
        /// <inheritdoc />
        public abstract string Name { get; }

        /// <inheritdoc />
        /// <remarks>Default: unit tests only.</remarks>
        public virtual ConventionScope Scope => ConventionScope.UnitTest;

        /// <inheritdoc />
        /// <remarks>Default: an error.</remarks>
        public virtual ConventionSeverity Severity => ConventionSeverity.Error;

        /// <inheritdoc />
        public void Check(ConventionContext context)
        {
            if (context is ApplicationConventionContext applicationContext) Check(applicationContext);
        }

        /// <summary>
        /// Checks the context, reporting each violation, with the offending member where there is one
        /// (<see cref="ConventionContext.Report(IConventionRule, System.Type, System.Reflection.MemberInfo, string,
        /// string)"/>).
        /// </summary>
        /// <param name="context">what is checked</param>
        protected abstract void Check(ApplicationConventionContext context);
    }
}
