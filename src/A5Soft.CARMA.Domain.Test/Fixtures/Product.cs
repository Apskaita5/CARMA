using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A plain entity: an identity constructor, a copy constructor, no preset identities, a required name.
    /// </summary>
    public sealed class Product : DomainEntity<Product>
    {
        private string _name;

        public Product(IDomainContext context) : base(context) { }

        public Product(DomainEntityIdentity<Product> identity, IDomainContext context, bool allowNewIdentity = false)
            : base(identity, context, allowNewIdentity) { }

        public Product(Product source) : base(source)
        {
            _name = source._name;
        }

        [Required]
        public string Name
        {
            get => _name;
            set => SetPropertyValue(ref _name, value);
        }

        public void Preset(string id) => SetId(id);

        public void PresetIdentity(DomainEntityIdentity<Product> identity) => SetId(identity);

        public void Old(string id) => MarkOld(id);

        public void OldIdentity(DomainEntityIdentity<Product> identity) => MarkOld(identity);

        public void New() => MarkNew();

        public void Del() => MarkDeleted();

        public void Clean() => MarkClean();

        public override string ToString() => "Product " + (Id?.Key ?? "new");
    }
}
