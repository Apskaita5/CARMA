using System;
using A5Soft.CARMA.Domain.Tests.Infrastructure;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    // the constructor shapes DefaultChildFactory chooses from

    public sealed class OptionalCtor : DomainEntity<OptionalCtor>
    {
        public OptionalCtor(IDomainContext context, string note = "x") : base(context)
        {
            Note = note;
        }

        public string Note { get; }
    }

    public sealed class MultiCtor : DomainEntity<MultiCtor>
    {
        public MultiCtor(IDomainContext context, string extra = "y") : base(context)
        {
            UsedConstructor = "two";
        }

        public MultiCtor(IDomainContext context) : base(context)
        {
            UsedConstructor = "one";
        }

        public string UsedConstructor { get; }
    }

    public sealed class ParameterlessOnly : DomainObject<ParameterlessOnly>
    {
        public ParameterlessOnly() : base(new DomainTestContext()) { }
    }

    public sealed class NoUsableConstructor : DomainObject<NoUsableConstructor>
    {
        public NoUsableConstructor(int value) : base(new DomainTestContext()) { }
    }

    public sealed class Thrower : DomainEntity<Thrower>
    {
        public Thrower(IDomainContext context) : base(context)
        {
            throw new FormatException("boom");
        }
    }
}
