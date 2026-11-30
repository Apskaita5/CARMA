using System;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Base class for allowed values rules of lookup properties: judges a typed lookup candidate.
    /// </summary>
    /// <typeparam name="TLookup">the lookup type (the property type or a base of it)</typeparam>
    /// <typeparam name="TMetadata">the type of the rule metadata (the rule attribute)</typeparam>
    public abstract class LookupAllowedValuesRuleBase<TLookup, TMetadata> : AllowedValuesRuleBase<TMetadata>
        where TLookup : class, IDomainEntityReference
        where TMetadata : IRuleMetadata
    {
        /// <inheritdoc />
        public sealed override Type CandidateType => typeof(TLookup);


        /// <inheritdoc />
        protected sealed override bool IsAllowed(object instance, object candidate, IPropertyMetadata property,
            TMetadata metadata) => IsAllowed(instance, (TLookup)candidate, metadata);

        /// <summary>
        /// Gets whether a lookup is allowed for the instance.
        /// </summary>
        /// <param name="instance">the entity instance</param>
        /// <param name="candidate">the lookup (never null)</param>
        /// <param name="metadata">the rule metadata</param>
        protected abstract bool IsAllowed(object instance, TLookup candidate, TMetadata metadata);
    }
}
