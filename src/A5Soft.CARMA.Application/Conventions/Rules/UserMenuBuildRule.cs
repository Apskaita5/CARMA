using System;
using A5Soft.CARMA.Application.Navigation.UserMenus;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary><see cref="CarmaRules.UserMenuBuild"/>: the user menu builds (<see cref="IUserMenuProvider"/>).</summary>
    internal sealed class UserMenuBuildRule : MenuBuildRule
    {
        public override string Name => CarmaRules.UserMenuBuild;

        protected override string What => "user menu";

        protected override Type ProviderType => typeof(IUserMenuProvider);

        protected override void Build(object provider) => ((IUserMenuProvider)provider).GetMenu();
    }
}
