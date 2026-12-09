using System;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules
{
    // ---- TrackedSetters: round orders (M3)

    public sealed class CvRoundOrder : DomainObject<CvRoundOrder>
    {
        private decimal _fit; private decimal _wrong; private double _wrongDouble; private float? _wrongFloat;
        private decimal _noRoundOrder; private decimal _computed;

        public CvRoundOrder(IDomainContext context) : base(context) { }

        [DataKind(DataKind.Amount, 2)]
        public decimal Fit { get => _fit; set => SetPropertyValue(ref _fit, value, 2); }

        [DataKind(DataKind.Amount, 2)]
        public decimal Wrong { get => _wrong; set => SetPropertyValue(ref _wrong, value, 4); }

        [DataKind(DataKind.Quantity, 3)]
        public double WrongDouble { get => _wrongDouble; set => SetPropertyValue(ref _wrongDouble, value, 2); }

        [DataKind(DataKind.Decimal, 1)]
        public float? WrongFloat { get => _wrongFloat; set => SetPropertyValue(ref _wrongFloat, value, 12); }

        // no round order declared: nothing to compare
        public decimal NoRoundOrder { get => _noRoundOrder; set => SetPropertyValue(ref _noRoundOrder, value, 4); }

        // a value computed in the setter: the digits are not read
        [DataKind(DataKind.Amount, 2)]
        public decimal Computed { get => _computed; set => SetPropertyValue(ref _computed, value * 2, 4); }
    }

    // ---- TrackedSetters: identities (B104)

    public sealed class CvIdentitySetter : DomainObject<CvIdentitySetter>
    {
        private DomainEntityIdentity<Customer> _byObject;
        private DomainEntityIdentity<Customer> _byValue;

        public CvIdentitySetter(IDomainContext context) : base(context) { }

        public DomainEntityIdentity<Customer> ByObject
        {
            get => _byObject;
            set => SetObjectPropertyValue(ref _byObject, value);
        }

        public DomainEntityIdentity<Customer> ByValue
        {
            get => _byValue;
            set => SetPropertyValue(ref _byValue, value);
        }
    }

    // ---- TrackedSetters: suspensions (M5)

    public sealed class CvSuspensions : DomainObject<CvSuspensions>
    {
        private string _name;
        private IDisposable _kept;

        public CvSuspensions(IDomainContext context) : base(context) { }

        public string Name { get => _name; set => SetPropertyValue(ref _name, value); }

        public void Using(string name)
        {
            using (SuspendBindings())
            using (SuspendValidation())
            {
                Name = name;
            }
        }

        public void UsingDeclaration(string name)
        {
            using var suspension = SuspendValidation();
            Name = name;
        }

        public IDisposable Returned() => SuspendBindings();

        public void Dropped(string name)
        {
            SuspendValidation();
            Name = name;
        }

        public void Kept() => _kept = SuspendBindings();

        public void DisposedWithoutFinally(string name)
        {
            var suspension = SuspendValidation();
            Name = name;
            suspension.Dispose();
        }
    }
}
