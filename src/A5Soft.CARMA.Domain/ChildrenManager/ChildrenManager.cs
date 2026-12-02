using A5Soft.CARMA.Domain.Rules;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace A5Soft.CARMA.Domain.ChildrenManager
{
    /// <summary>
    /// Handles the management of child fields for a given TClass.
    /// </summary>
     internal class ChildrenManager<TClass>
        where TClass : DomainObject<TClass>
    {
        private static readonly ConcurrentDictionary<Type, object> _cache =
            new ConcurrentDictionary<Type, object>();
        private TClass _parent;


        /// <summary>
        /// Initializes an instance of the ChildrenManager class.
        /// This constructor uses a specified parent and retrieves child fields from this parent to manage them.
        /// </summary>
        /// <param name="parent"> The parent object of the type TClass.</param>
        public ChildrenManager(TClass parent)
        {
            _parent = parent ?? throw new ArgumentNullException(nameof(parent));

            var info = (ChildrenInfo<TClass>)_cache.GetOrAdd(typeof(TClass),
                t => new ChildrenInfo<TClass>());

            ChildFields = info.ChildFields
                .Select(f => new ChildFieldManager<TClass>(f))
                .ToList();
        }

        /// <summary>
        /// Gets a read-only collection of child field managers.
        /// </summary>
        public IReadOnlyCollection<ChildFieldManager<TClass>> ChildFields { get; }


        /// <summary>
        /// Unhooks the child held by the field marked [ChildField] for a property.
        /// </summary>
        /// <param name="propertyName">the property's name</param>
        /// <exception cref="InvalidOperationException">no field is marked [ChildField] for the property</exception>
        public void UnregisterChildValueFor(string propertyName)
        {
            GetField(propertyName).RemoveEventsFor(_parent);
        }

        /// <summary>
        /// Hooks the child held by the field marked [ChildField] for a property: sets its parent and binding options
        /// and attaches the event handlers.
        /// </summary>
        /// <param name="propertyName">the property's name</param>
        /// <exception cref="InvalidOperationException">no field is marked [ChildField] for the property</exception>
        public void RegisterChildValueFor(string propertyName)
        {
            GetField(propertyName).AddEventsFor(_parent);
        }

        /// <summary>
        /// Checks that a value passed by ref as a property's child field is the one the field marked [ChildField] for
        /// the property holds (the same instance, or both null): a setter is passed the property's own field.
        /// </summary>
        /// <param name="propertyName">the property's name</param>
        /// <param name="currentValue">the current value of the field passed</param>
        /// <exception cref="InvalidOperationException">no field is marked [ChildField] for the property, or it holds
        /// another value</exception>
        public void EnsureFieldFor(string propertyName, object currentValue)
        {
            var field = GetField(propertyName);
            if (!ReferenceEquals(field.GetValue(_parent), currentValue)) throw new InvalidOperationException(
                $"The field passed for property {propertyName} of {typeof(TClass).FullName} is not its child field " +
                $"{field.FieldName} (marked [ChildField(\"{propertyName}\")]).");
        }

        /// <summary>
        /// Called when binding options change. Updates binding options for each bindable child field in relation to its parent.
        /// </summary>
        public void OnBindingOptionsChanged()
        {
            foreach (var item in ChildFields.Where(c => c.IsBindable))
            {
                item.UpdateBindingOptions(_parent);
            }
        }

        /// <summary>
        /// Restores all the event handlers for each of the child fields associated with the Parent object.
        /// </summary>
        public void RestoreEventHooks()
        {
            foreach (var item in ChildFields)
            {
                item.AddEventsFor(_parent);
            }
        }

        /// <summary>
        /// Checks if the collection ChildFields contains any new data.
        /// This is determined by looping through each item and checking if it has new data.
        /// </summary>
        /// <returns>
        /// Returns true if any item in ChildFields contains new data. Else, returns false.
        /// </returns>
        public bool ContainsNewData()
        {
            foreach (var item in ChildFields)
            {
                var result = item.GetChildAsStateful(_parent)?.ContainsNewData;
                if (result.HasValue && result.Value) return true;
            }
            return false;
        }

        /// <summary>
        /// Determines whether any child field of a parent item has been modified since the last save operation.
        /// </summary>
        /// <returns>
        /// True if at least one child field under the parent item has been modified; otherwise false.
        /// </returns>
        public bool IsDirty()
        {
            foreach (var item in ChildFields)
            {
                var result = item.GetChildAsStateful(_parent)?.IsDirty;
                if (result.HasValue && result.Value) return true;
            }
            return false;
        }

        /// <summary>
        /// Checks whether any of the child fields has warnings.
        /// </summary>
        /// <returns>
        /// Returns true if any child field has warnings. Otherwise, it returns false.
        /// </returns>
        public bool HasWarnings()
        {
            foreach (var item in ChildFields)
            {
                var result = item.GetChildAsStateful(_parent)?.HasWarnings;
                if (result.HasValue && result.Value) return true;
            }
            return false;
        }

        /// <summary>
        /// Validates the child fields of the parent object. Loops through each child field, checks if it's valid.
        /// If any child field is not valid, the method returns false.
        /// </summary>
        /// <returns>
        /// Returns a boolean value indicating whether all child fields are valid. If all fields are valid, it returns true. Otherwise, false.
        /// </returns>
        public bool IsValid()
        {
            foreach (var item in ChildFields)
            {
                var result = item.GetChildAsStateful(_parent)?.IsValid;
                if (result.HasValue && !result.Value) return false;
            }
            return true;
        }

        /// <summary>
        /// This method is used to check the rules for each child item in the list of ChildFields.
        /// It iterates over each child item, retrieves its state and checks the defined rules for that state.
        /// </summary>
        public void CheckRules()
        {
            foreach (var item in ChildFields)
            {
                item.GetChildAsStateful(_parent)?.CheckRules();
            }
        }

        /// <summary>
        /// Adds the broken rules of children to the specified BrokenRulesTreeNode.
        /// </summary>
        /// <param name="treeNode">The BrokenRulesTreeNode to which the broken rules are to be added.
        /// If it's null, an ArgumentNullException will be thrown.</param>
        public void AddChildrenBrokenRules(BrokenRulesTreeNode treeNode)
        {
            if (null == treeNode) throw new ArgumentNullException(nameof(treeNode));

            foreach (var item in ChildFields)
            {
                var stateful = item.GetChildAsStateful(_parent);
                if (null != stateful && !stateful.IsValid)
                    treeNode.AddBrokenRulesForChild(stateful.GetBrokenRulesTree(false));
            }
        }


        private ChildFieldManager<TClass> GetField(string propertyName)
        {
            if (string.IsNullOrWhiteSpace(propertyName))
                throw new ArgumentNullException(nameof(propertyName));

            var field = ChildFields.FirstOrDefault(f => f.PropertyName.Equals(propertyName, StringComparison.Ordinal));
            if (null == field) throw new InvalidOperationException(
                $"Type {typeof(TClass).FullName} has no child field for property {propertyName} " +
                "(a field marked [ChildField] with the property's name).");

            return field;
        }
    }
}