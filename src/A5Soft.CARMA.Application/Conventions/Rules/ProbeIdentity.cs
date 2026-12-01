using A5Soft.CARMA.Application.Authorization.Identity;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// A made-up administrator, holding every permission, for the rules over the app's container
    /// (<see cref="ContainerProbe"/>): the framework cannot create the app's own identity type. It never leaves the
    /// container checked.
    /// </summary>
    internal sealed class ProbeIdentity : CarmaIdentity
    {
        internal ProbeIdentity() : base("carma-conventions", "CARMA conventions", null, null, "carma-conventions",
            null, true, true) { }

        private ProbeIdentity(ProbeIdentity source) : base(source) { }

        protected override CarmaIdentity Clone() => new ProbeIdentity(this);
    }
}
