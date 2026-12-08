using System.Collections.Generic;
using A5Soft.CARMA.Domain.Metadata;

namespace A5Soft.CARMA.Domain.Rules
{
    /// <summary>
    /// Common interface for validation engines.
    /// </summary>
    public interface IValidationEngine
    {

        /// <summary>
        /// Gets a metadata for the entity that is the target of the validation engine.
        /// </summary>
        IEntityMetadata EntityMetadata { get; }


        /// <summary>
        /// Checks business rules for the property specified (excluding dependent properties)
        /// and returns a list of broken rules. (empty list, if no broken rules)
        /// </summary>
        /// <param name="instance">an instance of the entity to check the rules for</param>
        /// <param name="propName">a property (name) to check the rules for</param>
        /// <returns>a list of broken rules (empty list, if no broken rules)</returns>
        IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance, string propName);

        /// <summary>
        /// Checks business rules for the property specified and returns a list of broken rules.
        /// (empty list, if no broken rules)
        /// </summary>
        /// <param name="instance">an instance of the entity to check the rules for</param>
        /// <param name="propName">a property (name) to check the rules for</param>
        /// <param name="includeDependentProps">whether to check dependent properties as well</param>
        /// <returns>a list of broken rules (empty list, if no broken rules)</returns>
        IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance, string propName, bool includeDependentProps);

        /// <summary>
        /// Checks entity level business rules and returns a list of broken rules.
        /// (empty list, if no broken rules)
        /// </summary>
        /// <param name="instance">an instance of the entity to check the rules for</param>
        /// <returns>a list of broken rules (empty list, if no broken rules)</returns>
        IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance);

        /// <summary>
        /// Gets a value indicating whether the entity level checks (<see cref="GetBrokenRules(object)"/>) may change
        /// when a property changes: they read the property, or declare no properties they read (so depend on any).
        /// </summary>
        /// <param name="propName">the property that has changed (one without metadata included)</param>
        /// <returns>true if the entity level checks are to run again</returns>
        bool EntityValidationDependsOn(string propName);

        /// <summary>
        /// Checks all business rules for the entity instance and returns a list of broken rules.
        /// (empty list, if no broken rules)
        /// </summary>
        /// <param name="instance">an instance of the entity to check the rules for</param>
        /// <returns>a list of broken rules (empty list, if no broken rules)</returns>
        IReadOnlyCollection<BrokenRule> GetAllBrokenRules(object instance);

        /// <summary>
        /// Gets a list of properties (their names) which validation depends
        /// on the value of the property specified.
        /// </summary>
        /// <param name="propName">a name of the property to get dependent properties for</param>
        /// <returns>a list of properties (their names) which validation depends
        /// on the value of the property specified</returns>
        HashSet<string> GetDependentPropertyNames(string propName);

        /// <summary>
        /// Gets the constraints of a property from its unconditional rules of Error severity (no instance): required,
        /// length and value limits, file limits. Allowed values (choice list filtering) need an instance: without one,
        /// every candidate is allowed (<see cref="IPropertyConstraints.HasAllowedValues"/> tells whether rules apply).
        /// </summary>
        /// <param name="propName">the property name</param>
        IPropertyConstraints GetPropertyConstraints(string propName);

        /// <summary>
        /// Gets the constraints of a property for an entity instance: from its rules of Error severity enabled for the
        /// instance, plus the allowed values of a choice list (lookups, enums incl. flags) by every allowed values rule
        /// enabled for the instance. A snapshot: get new constraints when a property in
        /// <see cref="IPropertyConstraints.AllowedValuesDependOn"/> changes.
        /// </summary>
        /// <param name="instance">the entity instance</param>
        /// <param name="propName">the property name</param>
        IPropertyConstraints GetPropertyConstraints(object instance, string propName);
    }
}
