using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// A default implementation of validation engine using validation attributes.
    /// </summary>
    internal class DefaultValidationEngine : IValidationEngine
    {
        #region Fields

        private readonly EntityRulesMetadata _rulesMetadata;
        private readonly Dictionary<Type, IValidationRule> _rules;
        private readonly Dictionary<string, List<(IRuleMetadata Metadata, IAllowedValuesRule Rule)>> _allowedValuesRules
            = new Dictionary<string, List<(IRuleMetadata Metadata, IAllowedValuesRule Rule)>>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, IPropertyConstraints> _unboundConstraints
            = new ConcurrentDictionary<string, IPropertyConstraints>(StringComparer.Ordinal);

        #endregion

        #region Constructor

        internal DefaultValidationEngine(EntityRulesMetadata rulesMetadata,
            Func<Type, IValidationRule> resolveValidationRule)
        {
            if (null == resolveValidationRule) throw new ArgumentNullException(nameof(resolveValidationRule));

            _rulesMetadata = rulesMetadata ?? throw new ArgumentNullException(nameof(rulesMetadata));
            _rules = rulesMetadata.RequiredRules.ToDictionary(t => t, t => Resolve(t, resolveValidationRule));

            // allowed values rules per property; the candidate type must fit the property (fail when built)
            foreach (var property in EntityMetadata.Properties.Values)
            {
                foreach (var ruleMetadata in _rulesMetadata.GetRulesFor(property.Name))
                {
                    if (!_rules.TryGetValue(ruleMetadata.RuleType, out var rule)
                        || !(rule is IAllowedValuesRule allowedValuesRule)) continue;

                    var valueType = property.PropertyType.UnwrapNullable();
                    if (!allowedValuesRule.CandidateType.IsAssignableFrom(valueType))
                        throw new InvalidOperationException($"Allowed values rule {rule.GetType().FullName} on " +
                            $"{EntityMetadata.EntityType.FullName}.{property.Name} judges candidates of type " +
                            $"{allowedValuesRule.CandidateType.FullName}, not {valueType.FullName}.");

                    if (!_allowedValuesRules.TryGetValue(property.Name, out var list))
                    {
                        list = new List<(IRuleMetadata Metadata, IAllowedValuesRule Rule)>();
                        _allowedValuesRules.Add(property.Name, list);
                    }
                    list.Add((ruleMetadata, allowedValuesRule));
                }
            }
        }

        #endregion


        /// <inheritdoc cref="IValidationEngine.EntityMetadata" />
        public IEntityMetadata EntityMetadata => _rulesMetadata.EntityMetadata;


        /// <inheritdoc cref="IValidationEngine.GetBrokenRules(object, string)" />
        public IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance, string propName)
        {
            EnsureInstanceIsValid(instance);
            EnsurePropertyIsValid(propName);

            return GetBrokenRulesForProperty(instance, propName);
        }

        /// <inheritdoc cref="IValidationEngine.GetBrokenRules(object, string, bool)" />
        public IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance, string propName, bool includeDependentProps)
        {
            EnsureInstanceIsValid(instance);
            EnsurePropertyIsValid(propName);

            var result = new List<BrokenRule>();

            // Validate the requested property
            result.AddRange(GetBrokenRulesForProperty(instance, propName));

            if (!includeDependentProps) return result;

            foreach (var dependant in _rulesMetadata.GetDependantPropertiesFor(propName))
            {
                result.AddRange(GetBrokenRulesForProperty(instance, dependant));
            }

            return result;
        }

        /// <inheritdoc cref="IValidationEngine.GetBrokenRules(object)" />
        public IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance)
        {
            EnsureInstanceIsValid(instance);

            var result = new List<BrokenRule>();
            foreach (var ruleMetadata in _rulesMetadata.EntityValidationRules)
            {
                var brokenRule = CheckEntityRule(instance, ruleMetadata);
                if (null != brokenRule) result.Add(brokenRule);
            }

            return result;
        }

        /// <inheritdoc cref="IValidationEngine.EntityValidationDependsOn" />
        public bool EntityValidationDependsOn(string propName)
            => _rulesMetadata.EntityValidationDependsOn(propName);

        /// <inheritdoc cref="IValidationEngine.GetAllBrokenRules" />
        public IReadOnlyCollection<BrokenRule> GetAllBrokenRules(object instance)
        {
            EnsureInstanceIsValid(instance);

            var result = new List<BrokenRule>();

            result.AddRange(GetBrokenRules(instance));

            foreach (var propertyMetadata in EntityMetadata.Properties)
            {
                result.AddRange(GetBrokenRulesForProperty(instance, propertyMetadata.Key));
            }

            return result;
        }

        /// <inheritdoc cref="IValidationEngine.GetDependentPropertyNames" />
        public HashSet<string> GetDependentPropertyNames(string propName)
        {
            if (propName.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(propName));

            return _rulesMetadata.GetDependantPropertiesFor(propName).ToHashSet();
        }

        /// <inheritdoc cref="IValidationEngine.GetPropertyConstraints(string)" />
        public IPropertyConstraints GetPropertyConstraints(string propName)
        {
            EnsurePropertyIsValid(propName);
            return _unboundConstraints.GetOrAdd(propName, p => BuildConstraints(null, p));
        }

        /// <inheritdoc cref="IValidationEngine.GetPropertyConstraints(object, string)" />
        public IPropertyConstraints GetPropertyConstraints(object instance, string propName)
        {
            EnsureInstanceIsValid(instance);
            EnsurePropertyIsValid(propName);
            return BuildConstraints(instance, propName);
        }


        private IPropertyConstraints BuildConstraints(object instance, string propName)
        {
            var property = EntityMetadata.Properties[propName];

            var limits = new PropertyConstraintsBuilder();
            foreach (var ruleMetadata in _rulesMetadata.GetRulesFor(propName))
            {
                if (ruleMetadata.Severity != RuleSeverity.Error || !(ruleMetadata is IConstraintSource source)) continue;
                if (!IsEnabled(instance, property, ruleMetadata)) continue;
                source.ApplyTo(limits);
            }

            var candidateRules = new List<PropertyConstraints.CandidateRule>();
            var dependOn = new HashSet<string>(StringComparer.Ordinal);
            var hasAllowedValues = _allowedValuesRules.TryGetValue(propName, out var allowedValuesRules);
            if (hasAllowedValues)
            {
                foreach (var (ruleMetadata, rule) in allowedValuesRules)
                {
                    dependOn.UnionWith(ruleMetadata.GetRelatedProperties());
                    if (null == instance || !IsEnabled(instance, property, ruleMetadata)) continue;
                    candidateRules.Add(new PropertyConstraints.CandidateRule(rule,
                        new ValidationContext(instance, EntityMetadata, ruleMetadata, property)));
                }
                dependOn.Remove(propName);
            }

            return new PropertyConstraints(property, limits, null != instance, hasAllowedValues, candidateRules,
                dependOn.ToList().AsReadOnly());
        }

        private bool IsEnabled(object instance, IPropertyMetadata property, IRuleMetadata ruleMetadata)
        {
            if (null == instance) return ruleMetadata.EnabledProperty.IsNullOrWhiteSpace();
            return new ValidationContext(instance, EntityMetadata, ruleMetadata, property).IsEnabled();
        }

        private IValidationRule Resolve(Type ruleType, Func<Type, IValidationRule> resolveValidationRule)
        {
            IValidationRule rule;
            try
            {
                rule = resolveValidationRule(ruleType);
            }
            catch (InvalidOperationException ex)
            {
                // e.g. a tenant scoped rule in a scope without a tenant: say which entity needed which rule
                throw new InvalidOperationException($"Validation rule of type {ruleType.FullName} required by " +
                    $"{_rulesMetadata.EntityMetadata.EntityType.FullName} cannot be resolved in this scope: {ex.Message}", ex);
            }

            if (null == rule) throw new InvalidOperationException(
                $"Validation rule of type {ruleType.FullName} required by " +
                $"{_rulesMetadata.EntityMetadata.EntityType.FullName} is not configured.");

            if (!ruleType.IsInstanceOfType(rule)) throw new InvalidOperationException(
                $"Validation rule resolved for {ruleType.FullName} is of incompatible type {rule.GetType().FullName}.");

            return rule;
        }

        // an entity rule reports to the entity: a broken rule naming a property would be taken for that property's
        // and dropped when the property is checked again
        private BrokenRule CheckEntityRule(object instance, IRuleMetadata ruleMetadata)
        {
            if (!_rules.TryGetValue(ruleMetadata.RuleType, out var validator)) throw new InvalidOperationException(
                $"Validation rule of type {ruleMetadata.RuleType.FullName} is not configured.");

            var brokenRule = validator.GetValidationResult(new ValidationContext(instance, EntityMetadata, ruleMetadata));
            if (null != brokenRule && !brokenRule.Property.IsNullOrWhiteSpace()) throw new InvalidOperationException(
                $"Entity rule {validator.GetType().FullName} on {EntityMetadata.EntityType.FullName} reported a broken " +
                $"rule for property {brokenRule.Property}: an entity rule reports to the entity (no property).");

            return brokenRule;
        }

        private List<BrokenRule> GetBrokenRulesForProperty(object instance, string propName)
        {
            var result = new List<BrokenRule>();
            var rules = _rulesMetadata.GetRulesFor(propName);

            if (rules.Count < 1) return result;

            if (!EntityMetadata.Properties.TryGetValue(propName, out var propInfo))
                throw new InvalidOperationException($"No metadata defined for property {propName} of {EntityMetadata.EntityType.FullName}.");

            foreach (var rule in rules)
            {
                if (_rules.TryGetValue(rule.RuleType, out var validator))
                {
                    var brokenRule = validator.GetValidationResult(
                        new ValidationContext(instance, _rulesMetadata.EntityMetadata, rule, propInfo));
                    // a property rule reports to its property: a result naming none or another one would never be
                    // cleared by checking the property again (and one naming none would be taken for an entity's)
                    if (null != brokenRule && !string.Equals(brokenRule.Property, propName, StringComparison.Ordinal))
                        throw new InvalidOperationException($"Property rule {validator.GetType().FullName} on " +
                            $"{EntityMetadata.EntityType.FullName}.{propName} reported a broken rule for " +
                            $"{(brokenRule.Property.IsNullOrWhiteSpace() ? "no property" : "property " + brokenRule.Property)}: " +
                            "a property rule reports to the property it validates.");
                    if (null != brokenRule) result.Add(brokenRule);
                }
            }

            return result;
        }

        private void EnsureInstanceIsValid(object instance)
        {
            if (null == instance) throw new ArgumentNullException(nameof(instance));
            if (!EntityMetadata.EntityType.IsAssignableFrom(instance.GetType())) throw new ArgumentException(
                $"Instance of type {instance.GetType().FullName} is not assignable to entity type {EntityMetadata.EntityType.FullName}.",
                    nameof(instance));
        }

        private void EnsurePropertyIsValid(string propName)
        {
            if (propName.IsNullOrWhiteSpace()) throw new ArgumentNullException(nameof(propName));
            if (!EntityMetadata.Properties.ContainsKey(propName)) throw new ArgumentException(
                $"Property {propName} does not exist for type {EntityMetadata.EntityType.FullName}.",
                nameof(propName));
        }
    }
}
