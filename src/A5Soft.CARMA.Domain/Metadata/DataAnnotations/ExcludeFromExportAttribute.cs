using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Excludes a property from exports (<see cref="IPropertyMetadata.IsExportable"/>). Every other property that has
    /// metadata is exportable, whether displayed or not (e.g. ids); an exporter may name a property without
    /// <see cref="DisplayAttribute"/> by its technical name.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class ExcludeFromExportAttribute : Attribute { }
}
