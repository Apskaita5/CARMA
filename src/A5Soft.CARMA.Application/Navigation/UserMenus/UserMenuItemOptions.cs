using A5Soft.CARMA.Application.Navigation.Actions.Model;

namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// The options of a user menu item (<see cref="UserMenuBuilder"/>, <see cref="PluginUserMenuBuilder"/>).
    /// </summary>
    public sealed class UserMenuItemOptions
    {
        private readonly ActionDeclaration _item;


        internal UserMenuItemOptions(ActionDeclaration item)
        {
            _item = item;
        }


        /// <summary>
        /// The GUI asks the use case's confirmation question (from its metadata,
        /// <see cref="Domain.Metadata.IUseCaseMetadata.GetConfirmationQuestion"/>; required) before running the item;
        /// <c>{0}</c> in it is the user's name, or for entering a tenant the tenant's name.
        /// </summary>
        public UserMenuItemOptions Confirm()
        {
            _item.RequiresConfirmation = true;
            return this;
        }
    }
}
