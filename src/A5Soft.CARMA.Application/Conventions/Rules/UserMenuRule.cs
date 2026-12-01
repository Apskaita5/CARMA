using System.Linq;
using A5Soft.CARMA.Application.Navigation.UserMenus.Model;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.UserMenu"/>: an assembly defines at most one user menu, and it passes every check of
    /// <see cref="UserMenuCatalog"/> (use cases, arguments, the tenants query, no tenant scoped items) and
    /// <c>Confirm()</c> against the metadata. At startup the catalog itself checks the app, and plugins' items against it.
    /// </summary>
    internal sealed class UserMenuRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.UserMenu;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var definitions in context.UserMenuDefinitionTypes.GroupBy(t => t.Assembly))
            {
                var (catalog, found) = UserMenuCatalog.Build(definitions.ToList(), null);
                context.Report(this, found);
                context.Report(this, catalog.GetMetadataViolations(context.Metadata));
            }
        }
    }
}
