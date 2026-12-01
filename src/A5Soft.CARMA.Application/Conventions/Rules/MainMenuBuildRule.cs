using System;
using A5Soft.CARMA.Application.Navigation.MainMenus;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary><see cref="CarmaRules.MainMenuBuild"/>: the app's main menu builds (<see cref="IMainMenuProvider"/>).</summary>
    internal sealed class MainMenuBuildRule : MenuBuildRule
    {
        public override string Name => CarmaRules.MainMenuBuild;

        protected override string What => "main menu";

        protected override Type ProviderType => typeof(IMainMenuProvider);

        protected override void Build(object provider) => ((IMainMenuProvider)provider).GetMenu();
    }
}
