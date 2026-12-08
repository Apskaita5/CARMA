using System;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// Base attribute for entity validation rules.
    /// </summary>
    /// <remarks>
    /// <para>An entity rule reports to the entity itself: the broken rule it returns names no property (the engine
    /// throws otherwise). It is checked by <see cref="ITrackState.CheckRules"/> and again whenever a property it
    /// reads changes (<see cref="RelatedProperties"/>; every property when it declares none).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    public abstract class EntityValidationAttribute : Attribute, IRuleMetadata
    {
        /// <summary>
        /// The type of IEntityValidationRule to resolve from DI.
        /// </summary>
        public Type RuleType { get; }

        /// <summary>
        /// Severity level for this rule.
        /// </summary>
        public RuleSeverity Severity { get; }

        /// <inheritdoc cref="IRuleMetadata.NullIsValid"/>
        public bool NullIsValid => false;

        /// <inheritdoc cref="IRuleMetadata.EnabledProperty"/>
        public string EnabledProperty { get; set; } = string.Empty;

        /// <inheritdoc cref="IRuleMetadata.EnabledInversed"/>
        public bool EnabledInversed { get; set; } = false;

        /// <summary>
        /// Gets or sets the properties (names) the rule reads: the rule is checked again when one of them (or the
        /// <see cref="EnabledProperty"/>) changes. Null or empty for a rule checked again on every property change.
        /// </summary>
        /// <remarks>
        /// <para>Each must be a property with metadata of the entity (checked by
        /// <see cref="Conventions.CarmaRules.DomainMetadata"/>).</para>
        /// <para>Only the entity's own properties trigger the rule: editing a child item changes none of them. A rule
        /// that reads children (e.g. line amounts against a header total) lists the parent's cached property derived
        /// from them (e.g. the total), which announces its change when the children change.</para>
        /// </remarks>
        public string[] RelatedProperties { get; set; } = null;

        /// <summary>
        /// Gets a value indicating whether the rule is checked again on every property change: it declares no
        /// <see cref="RelatedProperties"/>.
        /// </summary>
        public bool DependsOnAnyProperty => null == RelatedProperties || !RelatedProperties.Any(p => !p.IsNullOrWhiteSpace());


        protected EntityValidationAttribute(Type ruleType, RuleSeverity severity)
        {
            RuleType = ruleType ?? throw new ArgumentNullException(nameof(ruleType));
            Severity = severity;

            if (!typeof(IValidationRule).IsAssignableFrom(ruleType))
                throw new ArgumentException($"Rule type must implement IValidationRule", nameof(ruleType));
        }


        /// <summary>
        /// Gets the properties (names) the rule reads: <see cref="RelatedProperties"/> and the
        /// <see cref="EnabledProperty"/>; a new set each time, a caller may change what it gets.
        /// </summary>
        public HashSet<string> GetRelatedProperties()
        {
            var result = new HashSet<string>(StringComparer.Ordinal);
            if (!EnabledProperty.IsNullOrWhiteSpace()) result.Add(EnabledProperty.Trim());
            if (null != RelatedProperties)
            {
                foreach (var name in RelatedProperties.Where(p => !p.IsNullOrWhiteSpace())) result.Add(name.Trim());
            }
            return result;
        }
    }
}
