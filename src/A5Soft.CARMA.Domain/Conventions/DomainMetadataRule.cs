using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// The metadata declarations of every type and enum (<see cref="DomainConventions.ValidateType(System.Type)"/>,
    /// <see cref="DomainConventions.ValidateEnum"/>). Unit tests only: at run time the same checks run for each type
    /// when its metadata is built.
    /// </summary>
    internal sealed class DomainMetadataRule : IConventionRule
    {
        public string Name => CarmaRules.DomainMetadata;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            // a base type checked here reports its own property shapes: once, not again for every derived type
            var checkedTypes = new HashSet<Type>(context.MetadataTypes);
            foreach (var type in context.MetadataTypes)
                Validate(context, type, () => DomainConventions.ValidateType(type, checkedTypes.Contains));
            foreach (var type in context.EnumTypes) Validate(context, type, () => DomainConventions.ValidateEnum(type));
        }

        private void Validate(ConventionContext context, Type type,
            Func<System.Collections.Generic.IReadOnlyList<ConventionViolation>> validate)
        {
            try
            {
                context.Report(this, validate());
            }
            catch (Exception ex)    // an attribute throwing when instantiated, e.g. an empty key
            {
                context.Report(this, type, string.Empty,
                    $"has an invalid metadata attribute: {(ex.InnerException ?? ex).Message}");
            }
        }
    }
}
