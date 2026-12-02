using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks the shape of domain objects (<see cref="CarmaRules.DomainObjectShape"/>).
    /// </summary>
    internal sealed class DomainObjectShapeRule : IConventionRule
    {
        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;


        public string Name => CarmaRules.DomainObjectShape;

        public ConventionScope Scope => ConventionScope.Both;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types.Where(t => t.IsClass && t.IsDomainObject()))
            {
                if ((type.Attributes & TypeAttributes.Serializable) != 0) context.Report(this, type, string.Empty,
                    "is [Serializable]: a domain object is never serialized; its DTO is");

                foreach (var field in type.GetFields(DeclaredInstance).Where(f => f.IsPublic))
                    context.Report(this, type, field, field.Name, "is a public field: a domain object's state is held " +
                        "in private fields behind tracked properties");

                foreach (var property in type.GetProperties(DeclaredInstance))
                {
                    var setter = property.GetSetMethod(true);
                    if (null == setter || setter.IsPrivate) continue;
                    if (null != type.GetField($"<{property.Name}>k__BackingField", DeclaredInstance))
                        context.Report(this, type, property, property.Name, "is an auto-property with a settable " +
                            "accessor: its changes are not tracked (use a backing field and a value setter)");
                }

                if (type.IsAbstract || type.ContainsGenericParameters) continue;

                var argument = type.GetDomainObjectArgument();
                if (argument != type) context.Report(this, type, string.Empty, $"derives from DomainObject<" +
                    $"{argument.Name}>, but its type argument must be the type itself");

                var dto = type.GetDtoType();
                if (null != dto) CheckDto(context, type, dto);
            }
        }

        private void CheckDto(ConventionContext context, Type type, Type dto)
        {
            if (null == type.GetConstructor(AnyInstance, null, new[] { dto, typeof(IDomainContext) }, null))
                context.Report(this, type, string.Empty, $"has no constructor ({dto.Name}, IDomainContext): its DTO " +
                    "cannot be turned back into it");

            if (dto.IsAbstract) return;

            if (null == dto.GetConstructor(Type.EmptyTypes) && !dto.GetConstructors(AnyInstance)
                .Any(c => c.IsDefined(typeof(SerializationConstructorAttribute), false)))
                context.Report(this, type, dto.Name, $"its DTO {dto.Name} has neither a public parameterless " +
                    "constructor nor a [SerializationConstructor]: it cannot be deserialized");

            if (null == dto.GetConstructor(AnyInstance, null, new[] { type }, null))
                context.Report(this, type, dto.Name, $"its DTO {dto.Name} has no constructor taking the domain object " +
                    $"({type.Name}), which ToDto calls");
        }
    }
}
