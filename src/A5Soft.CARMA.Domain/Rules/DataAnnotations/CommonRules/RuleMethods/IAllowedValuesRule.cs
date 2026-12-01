using System;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// A validation rule that judges a single candidate value of a choice list (a lookup, an enum value or, for flags,
    /// a single bit value): one predicate gives both the validation of the current value and the filtering of the
    /// choice list (<see cref="IPropertyConstraints"/>).
    /// </summary>
    /// <remarks>
    /// <para>Implement it by deriving from <see cref="AllowedValuesRuleBase{TMetadata}"/>,
    /// <see cref="LookupAllowedValuesRuleBase{TLookup, TMetadata}"/> or
    /// <see cref="EnumAllowedValuesRuleBase{TEnum, TMetadata}"/>, with a rule attribute (deriving from
    /// <see cref="PropertyValidationAttribute"/>) naming a rule interface that derives from this one.</para>
    /// <para>Conventions: only on a lookup, enum or nullable enum property (<see cref="Conventions.DomainConventions"/>);
    /// the property's value type is assignable to <see cref="CandidateType"/> (checked when the validation engine is
    /// built). The predicate is called for every candidate of a list: keep it cheap and synchronous (cache what it reads
    /// from injected services).</para>
    /// </remarks>
    public interface IAllowedValuesRule : IValidationRule
    {
        /// <summary>
        /// Gets the type every candidate is of (<see cref="object"/> for any).
        /// </summary>
        Type CandidateType { get; }

        /// <summary>
        /// Gets whether a candidate is allowed (no allocation, no localization). Null is allowed.
        /// </summary>
        /// <param name="context">the validation context of the property (instance, metadata, rule metadata)</param>
        /// <param name="candidate">the candidate</param>
        bool IsCandidateAllowed(IValidationContext context, object candidate);

        /// <summary>
        /// Gets the broken rule a candidate would cause, with the rule's severity and a localized description;
        /// null if allowed.
        /// </summary>
        /// <param name="context">the validation context of the property (instance, metadata, rule metadata)</param>
        /// <param name="candidate">the candidate</param>
        BrokenRule ValidateCandidate(IValidationContext context, object candidate);
    }
}
