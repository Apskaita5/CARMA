using System;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Base class for allowed values rules of enum (incl. flags and nullable) properties: judges a typed enum
    /// candidate, which for a flags enum is always a single bit value.
    /// </summary>
    /// <typeparam name="TEnum">the enum type of the property</typeparam>
    /// <typeparam name="TMetadata">the type of the rule metadata (the rule attribute)</typeparam>
    public abstract class EnumAllowedValuesRuleBase<TEnum, TMetadata> : AllowedValuesRuleBase<TMetadata>
        where TEnum : struct, Enum
        where TMetadata : IRuleMetadata
    {
        /// <inheritdoc />
        public sealed override Type CandidateType => typeof(TEnum);


        /// <inheritdoc />
        protected sealed override bool IsAllowed(object instance, object candidate, IPropertyMetadata property,
            TMetadata metadata) => IsAllowed(instance, (TEnum)candidate, metadata);

        /// <summary>
        /// Gets whether an enum value (for a flags enum, a single bit value) is allowed for the instance.
        /// </summary>
        /// <param name="instance">the entity instance</param>
        /// <param name="candidate">the value</param>
        /// <param name="metadata">the rule metadata</param>
        protected abstract bool IsAllowed(object instance, TEnum candidate, TMetadata metadata);
    }
}
