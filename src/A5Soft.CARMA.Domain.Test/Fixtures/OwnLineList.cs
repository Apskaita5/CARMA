namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A list that creates its own children and gates its savability.
    /// </summary>
    public sealed class OwnLineList : DomainBindingList<OrderLine>
    {
        public OwnLineList(IDomainContext context) : base(context)
        {
            ChildFactory = null;
        }

        public bool Blocked { get; set; }

        public override bool IsSavable => !Blocked && base.IsSavable;

        protected override OrderLine CreateNewChild() => new OrderLine(Context) { Name = "created" };
    }
}
