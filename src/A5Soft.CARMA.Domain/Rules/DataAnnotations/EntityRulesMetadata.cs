using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// Validation rules metadata container using validation attributes.
    /// </summary>
    internal class EntityRulesMetadata
    {
        #region Fields

        private static readonly string[] _noDependants = new string[] { };
        private static readonly IRuleMetadata[] _noRules = Array.Empty<IRuleMetadata>();
        private readonly ReadOnlyDictionary<string, List<IRuleMetadata>> _propertyValidationRules;
        private readonly Dictionary<string, HashSet<string>> _reverseDependencyMap =
            new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        // the properties the entity rules read (related and enabled properties); any, when a rule declares none
        private readonly HashSet<string> _entityValidationInputs = new HashSet<string>(StringComparer.Ordinal);
        private readonly bool _entityValidationDependsOnAny;

        #endregion

        #region Constructor

        public EntityRulesMetadata(IEntityMetadata metadata)
        {
            EntityMetadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            if (typeof(IDomainEntityReference).IsAssignableFrom(metadata.EntityType)) throw new ArgumentException(
                $"Cannot create validation engine for reference to an entity {EntityMetadata.EntityType.FullName}.");

            var requiredRules = new HashSet<Type>();

            EntityValidationRules = new ReadOnlyCollection<IRuleMetadata>(EntityMetadata.EntityType
                .GetCustomAttributesWithInheritance<EntityValidationAttribute>()
                .Select(a => (IRuleMetadata)a).ToList());
            
            foreach (var rule in EntityValidationRules)
            {
                if (!requiredRules.Contains(rule.RuleType)) requiredRules.Add(rule.RuleType);

                if (rule is EntityValidationAttribute entityRule && entityRule.DependsOnAnyProperty)
                {
                    _entityValidationDependsOnAny = true;
                    continue;
                }

                foreach (var related in rule.GetRelatedProperties())
                {
                    if (!EntityMetadata.Properties.ContainsKey(related))
                        throw new InvalidOperationException($"Entity rule {rule.RuleType.Name} on " +
                            $"{EntityMetadata.EntityType.Name} references unknown property {related}.");
                    _entityValidationInputs.Add(related);
                }
            }

            var relevantProperties = EntityMetadata.EntityType.GetProperties()
                .Where(p => EntityMetadata.Properties.ContainsKey(p.Name));

            var validationRules = new Dictionary<string, List<IRuleMetadata>>();
            foreach (var propInfo in relevantProperties)
            {
                var rulesForProperty = ReadPropertyRules(EntityMetadata.EntityType, propInfo);

                validationRules.Add(propInfo.Name, rulesForProperty);

                foreach (var rule in rulesForProperty)
                {
                    if (!requiredRules.Contains(rule.RuleType)) requiredRules.Add(rule.RuleType);

                    foreach (var dependencySource in rule.GetRelatedProperties())
                    {
                        if (string.Equals(dependencySource, propInfo.Name, StringComparison.Ordinal)) continue;
                        if (!EntityMetadata.Properties.ContainsKey(dependencySource))
                            throw new InvalidOperationException($"Rule {rule.RuleType.Name} on {EntityMetadata.EntityType.Name}." +
                                $"{propInfo.Name} references unknown property {dependencySource}.");

                        if (!_reverseDependencyMap.TryGetValue(dependencySource, out var dependants))
                        {
                            dependants = new HashSet<string>(StringComparer.Ordinal);
                            _reverseDependencyMap[dependencySource] = dependants;
                        }

                        if (!dependants.Contains(propInfo.Name)) dependants.Add(propInfo.Name);
                    }
                }
            }

            _propertyValidationRules = new ReadOnlyDictionary<string, List<IRuleMetadata>>(validationRules);
            RequiredRules = requiredRules.ToArray();
        }

        private static List<IRuleMetadata> ReadPropertyRules(Type entityType, PropertyInfo propInfo)
        {
            try
            {
                return propInfo.GetCustomAttributesWithInheritance<PropertyValidationAttribute>()
                    .Select(a => (IRuleMetadata)a).ToList();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"Invalid validation attribute on {entityType.FullName}.{propInfo.Name}: " +
                    $"{(ex.InnerException ?? ex).Message}", ex);
            }
        }

        #endregion

        #region Properties

        public IEntityMetadata EntityMetadata { get; }

        public Type[] RequiredRules { get; }

        public ReadOnlyCollection<IRuleMetadata> EntityValidationRules { get; }

        #endregion

        #region Methods

        public string[] GetDependantPropertiesFor(string propName)
        {
            if (_reverseDependencyMap.TryGetValue(propName, out var dependants)
                && dependants.Count > 0) return dependants.ToArray();
            return _noDependants;
        }

        /// <summary>
        /// Gets a value indicating whether the entity rules are to be checked again when a property changes: a rule
        /// reads it, or declares no properties it reads.
        /// </summary>
        public bool EntityValidationDependsOn(string propName)
            => _entityValidationDependsOnAny || (null != propName && _entityValidationInputs.Contains(propName));

        public IReadOnlyList<IRuleMetadata> GetRulesFor(string propName)
        {
            if (_propertyValidationRules.TryGetValue(propName, out var result))
                return result;
            return _noRules;
        }

        #endregion
    }
}
