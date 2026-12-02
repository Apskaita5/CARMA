using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks the child fields of domain objects (<see cref="CarmaRules.ChildFields"/>).
    /// </summary>
    internal sealed class ChildFieldsRule : IConventionRule
    {
        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;


        public string Name => CarmaRules.ChildFields;

        public ConventionScope Scope => ConventionScope.Both;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types.Where(t => t.IsClass))
            {
                var isDomainObject = type.IsDomainObject();
                foreach (var field in type.GetFields(DeclaredInstance))
                {
                    var attribute = field.GetCustomAttribute<ChildFieldAttribute>();
                    if (null == attribute)
                    {
                        if (isDomainObject && typeof(ITrackState).IsAssignableFrom(field.FieldType))
                            context.Report(this, type, field, field.Name, $"holds a stateful child " +
                                $"({field.FieldType.Name}) but is not marked [ChildField]: its changes, validity and " +
                                "dirtiness do not cascade to the parent");
                        continue;
                    }

                    if (!isDomainObject)
                    {
                        context.Report(this, type, field, field.Name, "is marked [ChildField], but its type is not a " +
                            "domain object (DomainObject<T>): the mark has no effect");
                        continue;
                    }

                    CheckField(context, type, field, attribute.PropertyName);
                }

                if (isDomainObject) CheckOneFieldPerProperty(context, type);
            }
        }

        private void CheckField(ConventionContext context, Type type, FieldInfo field, string propertyName)
        {
            var property = type.FindProperty(propertyName);
            if (null == property) context.Report(this, type, field, field.Name,
                $"is marked [ChildField(\"{propertyName}\")], but the type has no property {propertyName}");
            else if (!property.PropertyType.IsAssignableFrom(field.FieldType)) context.Report(this, type, field,
                field.Name, $"is of type {field.FieldType.Name}, which property {propertyName} (of type " +
                $"{property.PropertyType.Name}) cannot return");

            if (!field.FieldType.IsTrackable()) context.Report(this, type, field, field.Name,
                $"is of type {field.FieldType.Name}, which is not trackable (ITrackState, INotifyPropertyChanged, " +
                "IBindingList or INotifyCollectionChanged): marking it [ChildField] has no effect");
        }

        private void CheckOneFieldPerProperty(ConventionContext context, Type type)
        {
            foreach (var group in type.GetFieldsInHierarchy(DomainTypes.IsFrameworkType)
                .Select(f => (Field: f, Attribute: f.GetCustomAttribute<ChildFieldAttribute>()))
                .Where(f => null != f.Attribute)
                .GroupBy(f => f.Attribute.PropertyName, StringComparer.Ordinal)
                .Where(g => g.Count() > 1 && g.Any(f => f.Field.DeclaringType == type)))
            {
                context.Report(this, type, string.Empty, $"has more than one field marked [ChildField(\"{group.Key}\")] " +
                    $"({string.Join(", ", group.Select(f => f.Field.Name))}): a property has one child field");
            }
        }
    }
}
