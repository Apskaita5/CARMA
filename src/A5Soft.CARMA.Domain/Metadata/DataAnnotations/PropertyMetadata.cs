using System;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using A5Soft.CARMA.Domain.Reflection;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Default implementation of <see cref="IPropertyMetadata"/> using <see cref="DisplayAttribute"/>,
    /// <see cref="DataKindAttribute"/>, <see cref="ListColumnAttribute"/>, <see cref="ExcludeFromExportAttribute"/> and
    /// <see cref="VisibleWhenAttribute"/>.
    /// </summary>
    /// <remarks>Built by <see cref="EntityMetadata"/> after the declarations of the entity type passed the conventions
    /// (<see cref="Conventions.DomainConventions.ValidateType"/>). Everything but the texts is computed once; the texts
    /// are resolved on every call (current UI culture).</remarks>
    internal class PropertyMetadata : IPropertyMetadata
    {
        private readonly DisplayAttribute _display;
        private readonly Assembly _displayAssembly;
        private readonly Func<object, object> _getter;
        private readonly Func<object, object> _visibilityGetter;
        private readonly bool _visibilityInversed;
        private readonly bool _hasNullValueText;


        internal PropertyMetadata(Type entityType, PropertyInfo propInfo)
        {
            EntityType = entityType ?? throw new ArgumentNullException(nameof(entityType));
            if (null == propInfo) throw new ArgumentNullException(nameof(propInfo));

            Name = propInfo.Name;
            DeclaringType = propInfo.DeclaringType;
            PropertyType = propInfo.PropertyType;
            IsReadOnly = null == propInfo.GetSetMethod(false);
            _getter = CreateGetter(propInfo);

            _display = propInfo.GetCustomAttributeWithInheritance<DisplayAttribute>(out var displayDeclaredOn);
            if (null != _display)
            {
                _displayAssembly = (displayDeclaredOn.DeclaringType ?? DeclaringType).Assembly;
                ResourceResolver.EnsureConfigured(_displayAssembly);
            }

            var valueType = Nullable.GetUnderlyingType(PropertyType) ?? PropertyType;

            var dataKind = propInfo.GetCustomAttributeWithInheritance<DataKindAttribute>();
            DataKind = dataKind?.Kind ?? DataKindExtensions.InferFrom(PropertyType);
            if (null != dataKind?.RoundOrder) RoundOrder = dataKind.RoundOrder;
            else if (DataKind == DataKind.Integer || DataKind == DataKind.Year) RoundOrder = 0;
            if (null != dataKind && dataKind.Lines > 0) SuggestedLines = dataKind.Lines;

            IsExportable = null == propInfo.GetCustomAttributeWithInheritance<ExcludeFromExportAttribute>();

            var listColumn = propInfo.GetCustomAttributeWithInheritance<ListColumnAttribute>();
            ListOperations = listColumn?.Operations ?? ListOperations.None;
            Summary = listColumn?.Summary ?? SummaryKind.None;

            EnumMetadata = valueType.IsEnum ? DefaultMetadataProvider.GetDefaultEnumMetadata(valueType) : null;
            _hasNullValueText = null != Nullable.GetUnderlyingType(PropertyType) || DataKind == DataKind.Lookup;

            var visibleWhen = propInfo.GetCustomAttributeWithInheritance<VisibleWhenAttribute>();
            if (null != visibleWhen)
            {
                var condition = FindInstanceProperty(entityType, visibleWhen.ConditionProperty);
                if (null == condition || condition.PropertyType != typeof(bool)) throw new InvalidOperationException(
                    $"Visibility condition {visibleWhen.ConditionProperty} of {entityType.FullName}.{Name} " +
                    "is not a bool property of the entity.");

                VisibilityDependsOn = condition.Name;
                _visibilityGetter = CreateGetter(condition);
                _visibilityInversed = visibleWhen.Inversed;
            }
        }


        #region Properties

        /// <inheritdoc cref="IPropertyMetadata.EntityType" />
        public Type EntityType { get; }

        /// <inheritdoc cref="IPropertyMetadata.DeclaringType" />
        public Type DeclaringType { get; }

        /// <inheritdoc cref="IPropertyMetadata.Name" />
        public string Name { get; }

        /// <inheritdoc cref="IPropertyMetadata.IsReadOnly" />
        public bool IsReadOnly { get; }

        /// <inheritdoc cref="IPropertyMetadata.PropertyType" />
        public Type PropertyType { get; }

        /// <inheritdoc cref="IPropertyMetadata.IsDisplayDefined" />
        public bool IsDisplayDefined => null != _display;

        /// <inheritdoc cref="IPropertyMetadata.DataKind" />
        public DataKind DataKind { get; }

        /// <inheritdoc cref="IPropertyMetadata.RoundOrder" />
        public int? RoundOrder { get; }

        /// <inheritdoc cref="IPropertyMetadata.SuggestedLines" />
        public int? SuggestedLines { get; }

        /// <inheritdoc cref="IPropertyMetadata.IsExportable" />
        public bool IsExportable { get; }

        /// <inheritdoc cref="IPropertyMetadata.ListOperations" />
        public ListOperations ListOperations { get; }

        /// <inheritdoc cref="IPropertyMetadata.Summary" />
        public SummaryKind Summary { get; }

        /// <inheritdoc cref="IPropertyMetadata.EnumMetadata" />
        public IEnumMetadata EnumMetadata { get; }

        /// <inheritdoc cref="IPropertyMetadata.VisibilityDependsOn" />
        public string VisibilityDependsOn { get; }

        #endregion

        #region Interface Methods

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayName" />
        public string GetDisplayName() => Resolve(DisplayAttribute.NameMember) ?? Name.SplitCamelCase();

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayShortName" />
        public string GetDisplayShortName() => Resolve(DisplayAttribute.ShortNameMember) ?? GetDisplayName();

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayDescription" />
        public string GetDisplayDescription() => Resolve(DisplayAttribute.DescriptionMember) ?? string.Empty;

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayPrompt" />
        public string GetDisplayPrompt() => Resolve(DisplayAttribute.PromptMember) ?? string.Empty;

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayEditHint" />
        public string GetDisplayEditHint() => Resolve(DisplayAttribute.EditHintMember) ?? string.Empty;

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayNullValue" />
        public string GetDisplayNullValue()
            => _hasNullValueText ? Resolve(DisplayAttribute.NullValueMember) ?? string.Empty : string.Empty;

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayOrder" />
        public int GetDisplayOrder() => _display?.GetOrder() ?? DisplayAttribute.DefaultOrder;

        /// <inheritdoc cref="IPropertyMetadata.GetDisplayWidthHint" />
        public int GetDisplayWidthHint()
        {
            switch (DataKind)
            {
                case DataKind.Text:
                case DataKind.Email:
                case DataKind.Lookup:
                case DataKind.File:
                    return 30;
                case DataKind.MultilineText:
                case DataKind.Url:
                case DataKind.Html:
                    return 40;
                case DataKind.Code:
                case DataKind.Phone:
                case DataKind.Password:
                    return 15;
                case DataKind.Year:
                    return 4;
                case DataKind.Integer:
                    return GetIntegerWidth(Nullable.GetUnderlyingType(PropertyType) ?? PropertyType);
                case DataKind.Decimal:
                case DataKind.Amount:
                case DataKind.Quantity:
                    return 12 + (RoundOrder ?? 2);
                case DataKind.Percent:
                    return 7;
                case DataKind.Date:
                    return 10;
                case DataKind.DateTime:
                    return 16;
                case DataKind.Month:
                    return 7;
                case DataKind.Time:
                    return 5;
                case DataKind.Duration:
                    return 8;
                case DataKind.Boolean:
                    return 1;
                case DataKind.Enum:
                    return EnumMetadata?.Values.Select(v => v.GetDisplayName().Length)
                        .DefaultIfEmpty(10).Max() ?? 10;
                default:
                    return 0;
            }
        }

        /// <inheritdoc cref="IPropertyMetadata.IsVisible" />
        public bool IsVisible(object instance)
        {
            if (null == _visibilityGetter) return true;
            if (null == instance) throw new ArgumentNullException(nameof(instance));

            var value = (bool)Invoke(_visibilityGetter, instance);
            return _visibilityInversed ? !value : value;
        }

        /// <inheritdoc cref="IPropertyMetadata.GetValue" />
        public object GetValue(object instance)
        {
            if (null == instance) throw new ArgumentNullException(nameof(instance));
            return Invoke(_getter, instance);
        }


        #endregion

        #region Helper Methods

        internal static PropertyInfo FindInstanceProperty(Type type, string name)
        {
            for (var current = type; null != current; current = current.BaseType)
            {
                var found = current.GetProperties(BindingFlags.Instance | BindingFlags.Public
                    | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .FirstOrDefault(p => p.Name == name && p.GetIndexParameters().Length < 1);
                if (null != found) return found;
            }

            if (type.IsInterface)
            {
                return type.GetInterfaces().Select(i => i.GetProperty(name))
                    .FirstOrDefault(p => null != p && p.GetIndexParameters().Length < 1);
            }

            return null;
        }

        private static Func<object, object> CreateGetter(PropertyInfo propertyInfo)
        {
            // Parameter: (object instance)
            var instanceParam = Expression.Parameter(typeof(object), "instance");
            // Convert instance to declaring type (throws InvalidCastException for a wrong type)
            var typedInstance = Expression.Convert(instanceParam, propertyInfo.DeclaringType);
            // Access property
            var propertyAccess = Expression.Property(typedInstance, propertyInfo);
            // Box value type -> object
            var boxed = Expression.Convert(propertyAccess, typeof(object));
            // Compile lambda: (object instance) => (object)((T)instance).Property
            return Expression.Lambda<Func<object, object>>(boxed, instanceParam).Compile();
        }

        private object Invoke(Func<object, object> getter, object instance)
        {
            try
            {
                return getter(instance);
            }
            catch (InvalidCastException ex)
            {
                // the compiled cast throws for a wrong instance type: no reflection check on the hot path
                throw new ArgumentException($"Instance of type {instance.GetType().FullName} " +
                    $"is not assignable to {DeclaringType.FullName}.", nameof(instance), ex);
            }
        }

        private string Resolve(string member)
        {
            if (null == _display) return null;
            return ResourceResolver.Resolve(_displayAssembly, _display.Key, member);
        }

        private static int GetIntegerWidth(Type type)
        {
            if (type == typeof(byte) || type == typeof(sbyte)) return 3;
            if (type == typeof(short) || type == typeof(ushort)) return 6;
            if (type == typeof(int) || type == typeof(uint)) return 10;
            return 15;
        }

        #endregion
    }
}
