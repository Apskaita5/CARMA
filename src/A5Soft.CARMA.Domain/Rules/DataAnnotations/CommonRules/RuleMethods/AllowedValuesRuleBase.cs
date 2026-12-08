using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods
{
    /// <summary>
    /// Base class for allowed values rules (<see cref="IAllowedValuesRule"/>): a custom rule only implements
    /// <see cref="IsAllowed"/> (is this single candidate allowed?) and the localized message.
    /// </summary>
    /// <typeparam name="TMetadata">the type of the rule metadata (the rule attribute)</typeparam>
    /// <remarks>
    /// Validation of the current value judges every candidate it consists of: the value itself, or, for a flags enum,
    /// every single bit value set in it (zero is valid). A rule about combinations of flags ("A excludes B") is an
    /// ordinary custom rule, not an allowed values rule.
    /// </remarks>
    public abstract class AllowedValuesRuleBase<TMetadata> : PropertyValidationRuleBase<TMetadata>, IAllowedValuesRule
        where TMetadata : IRuleMetadata
    {
        /// <inheritdoc cref="IAllowedValuesRule.CandidateType"/>
        public virtual Type CandidateType => typeof(object);


        /// <inheritdoc cref="IAllowedValuesRule.IsCandidateAllowed"/>
        public bool IsCandidateAllowed(IValidationContext context, object candidate)
        {
            EnsureContext(context);
            if (null == candidate) return true;
            return IsAllowed(context.Instance, candidate, context.PropertyMetadata, (TMetadata)context.RuleMetadata);
        }

        /// <inheritdoc cref="IAllowedValuesRule.ValidateCandidate"/>
        public BrokenRule ValidateCandidate(IValidationContext context, object candidate)
        {
            if (IsCandidateAllowed(context, candidate)) return null;

            return new BrokenRule(GetType().FullName, context.PropertyMetadata.Name,
                ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                    GetLocalizedErrorMessageFor(context.PropertyMetadata.GetDisplayName(),
                    DescribeCandidate(candidate, context.PropertyMetadata))), context.RuleMetadata.Severity);
        }


        /// <summary>
        /// Gets whether a single candidate is allowed for the instance.
        /// </summary>
        /// <param name="instance">the entity instance</param>
        /// <param name="candidate">the candidate (never null): a lookup, an enum value or a single bit value</param>
        /// <param name="property">the property metadata</param>
        /// <param name="metadata">the rule metadata</param>
        protected abstract bool IsAllowed(object instance, object candidate, IPropertyMetadata property,
            TMetadata metadata);

        /// <summary>
        /// Gets a localized error message for a candidate not allowed.
        /// </summary>
        /// <param name="localizedPropName">the localized property name</param>
        /// <param name="candidateDescription">the description of the candidate (a lookup's <c>ToString()</c>, an enum
        /// value's localized name)</param>
        protected abstract string GetLocalizedErrorMessageFor(string localizedPropName, string candidateDescription);


        /// <inheritdoc />
        protected sealed override string GetErrorDescription(object instance, object value,
            IEntityMetadata entityMetadata, IPropertyMetadata propertyMetadata, TMetadata ruleMetadata)
        {
            foreach (var candidate in GetCandidatesOf(value, propertyMetadata))
            {
                if (!IsAllowed(instance, candidate, propertyMetadata, ruleMetadata))
                    return ValueHelpers.EnsureMessage(this, nameof(GetLocalizedErrorMessageFor),
                        GetLocalizedErrorMessageFor(propertyMetadata.GetDisplayName(),
                        DescribeCandidate(candidate, propertyMetadata)));
            }

            return null;
        }


        private static IEnumerable<object> GetCandidatesOf(object value, IPropertyMetadata property)
        {
            if (null == value) return Enumerable.Empty<object>();
            if (property.EnumMetadata?.IsFlags == true)
                return property.EnumMetadata.GetSetFlags(value).Select(f => f.Value);
            return new[] { value };
        }

        private static string DescribeCandidate(object candidate, IPropertyMetadata property)
        {
            if (null == candidate) return string.Empty;
            if (null != property.EnumMetadata) return property.EnumMetadata.GetDisplayName(candidate);
            return candidate.ToString() ?? string.Empty;
        }

        private static void EnsureContext(IValidationContext context)
        {
            if (null == context) throw new ArgumentNullException(nameof(context));
            if (null == context.Instance) throw new ArgumentException("Instance cannot be null.", nameof(context));
            if (null == context.PropertyMetadata) throw new ArgumentException("PropertyMetadata cannot be null.",
                nameof(context));
            if (!(context.RuleMetadata is TMetadata)) throw new ArgumentException(
                $"RuleMetadata is not of type {typeof(TMetadata).FullName}.", nameof(context));
        }
    }
}
