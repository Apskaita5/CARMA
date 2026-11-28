using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Actions;
using A5Soft.CARMA.Application.Navigation.Actions.Model;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.UserMenus.Model
{
    /// <summary>
    /// What the user menu definition and the plugins declare, before validation.
    /// </summary>
    internal sealed class UserMenuParts
    {
        internal UserMenuParts(Type declaringType)
        {
            DeclaringType = declaringType;
        }


        internal Type DeclaringType { get; }

        internal ActionDeclaration Profile { get; set; }

        internal TenantSource Tenants { get; set; }

        internal List<ActionDeclaration> Items { get; } = new List<ActionDeclaration>();

        internal List<(PluginAssembly Plugin, ActionDeclaration Item)> PluginItems { get; }
            = new List<(PluginAssembly, ActionDeclaration)>();

        internal ActionDeclaration LeaveTenant { get; set; }

        internal ActionDeclaration Logout { get; set; }

        internal ActionDeclaration Login { get; set; }


        /// <summary>Every declaration, the tenant entering one included.</summary>
        internal IEnumerable<ActionDeclaration> All
        {
            get
            {
                if (null != Profile) yield return Profile;
                if (null != Tenants) yield return Tenants.Enter;
                foreach (var item in Items) yield return item;
                foreach (var (_, item) in PluginItems) yield return item;
                if (null != LeaveTenant) yield return LeaveTenant;
                if (null != Logout) yield return Logout;
                if (null != Login) yield return Login;
            }
        }


        internal ActionDeclaration Add(ActionKind kind, Type useCaseType, Type declaringType = null)
            => new ActionDeclaration(ActionTargetKind.UserMenu, typeof(UserMenu), null, kind, useCaseType, false, false,
                declaringType ?? DeclaringType)
            {
                Mode = NavigationMode.New
            };


        /// <summary>
        /// The tenants the current user may enter: the query use case, its rows, and the use case entering one.
        /// </summary>
        internal sealed class TenantSource
        {
            internal TenantSource(Type queryUseCaseType, Type rowType, ActionDeclaration enter,
                Func<object, string> id, Func<object, string> name)
            {
                QueryUseCaseType = queryUseCaseType;
                RowType = rowType;
                Enter = enter;
                Id = id;
                Name = name;
            }

            internal Type QueryUseCaseType { get; }

            internal Type RowType { get; }

            internal ActionDeclaration Enter { get; }

            internal Func<object, string> Id { get; }

            internal Func<object, string> Name { get; }

            /// <summary>Invokes the query; set at startup.</summary>
            internal UseCaseMethod Query { get; set; }
        }
    }
}
