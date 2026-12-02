using System.Linq;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Reflection;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Walks the DTOs of domain objects as serialized, with no domain object allowed anywhere
    /// (<see cref="CarmaRules.DtoShape"/>).
    /// </summary>
    internal sealed class DtoShapeRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.DtoShape;

        protected override void Check(ApplicationConventionContext context)
        {
            DataPortalContractResolver resolver = null;

            foreach (var type in context.Types.Where(t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters))
            {
                var dto = type.GetDtoType();
                if (null == dto || dto.ContainsGenericParameters) continue;

                if (null == resolver) resolver = new DataPortalContractResolver();
                var walker = new DataPortalWalker(resolver,
                    (member, path, message) => context.Report(this, type, member, path, message), false);
                walker.ValidateValue(dto, $"DTO {dto.Name}", true, null);
            }
        }
    }
}
