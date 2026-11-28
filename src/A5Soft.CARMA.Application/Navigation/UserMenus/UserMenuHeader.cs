namespace A5Soft.CARMA.Application.Navigation.UserMenus
{
    /// <summary>
    /// The head of the user menu: who the current user is.
    /// </summary>
    public sealed class UserMenuHeader
    {
        internal UserMenuHeader(string displayName, string initials, bool isAuthenticated, string tenantId)
        {
            DisplayName = displayName;
            Initials = initials;
            IsAuthenticated = isAuthenticated;
            TenantId = tenantId;
        }


        /// <summary>Gets the user's name (<see cref="Authorization.Identity.CarmaIdentity.UserName"/>); null for an
        /// anonymous scope.</summary>
        public string DisplayName { get; }

        /// <summary>Gets the user's initials, e.g. for an avatar: the first letters of the first and the last word of
        /// the user name (<see cref="Authorization.Identity.CarmaIdentity.UserName"/>), or one letter for a single
        /// word; null for an anonymous scope.</summary>
        public string Initials { get; }

        /// <summary>Gets whether the user is authenticated (logged in, and past the second factor).</summary>
        public bool IsAuthenticated { get; }

        /// <summary>Gets whether the user is within a tenant.</summary>
        public bool IsInTenant => !string.IsNullOrWhiteSpace(TenantId);

        /// <summary>Gets the identifier of the tenant the user is within; null for none. Its name comes with the tenants
        /// (<see cref="TenantEntry.IsCurrent"/>), when loaded.</summary>
        public string TenantId { get; }
    }
}
