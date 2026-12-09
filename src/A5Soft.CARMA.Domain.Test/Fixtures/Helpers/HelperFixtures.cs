using System;
using A5Soft.CARMA.Domain.Events;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.Helpers
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Class | AttributeTargets.Interface,
        AllowMultiple = true, Inherited = true)]
    public sealed class TagAttribute : Attribute
    {
        public TagAttribute(string value) => Value = value;

        public string Value { get; }

        public override string ToString() => Value;
    }

    [Tag("interface")]
    public interface IRfTagged
    {
        [Tag("interface")]
        string Name { get; }
    }

    [Tag("base")]
    public class RfBase
    {
        [Tag("base")]
        public virtual string Name { get; set; }

        public string Hidden { get; set; }
    }

    [Tag("class")]
    public class RfDerived : RfBase, IRfTagged
    {
        [Tag("class")]
        public override string Name { get; set; }

        public new int Hidden { get; set; }
    }

    public interface IRfCoded
    {
        [Tag("coded")]
        string Code { get; }
    }

    public class RfCodeBase
    {
        public string Code { get; set; }
    }

    /// <summary>
    /// Implements an interface for a property its base class declares.
    /// </summary>
    public sealed class RfCodeDerived : RfCodeBase, IRfCoded { }

    public interface IRfFirst
    {
        string First { get; }

        string Shared { get; }
    }

    public interface IRfSecond : IRfFirst
    {
        string Second { get; }

        new string Shared { get; }
    }

    public sealed class TestAppEvent : AppEventBase
    {
        public TestAppEvent(IClock clock) : base(clock) { }

        public TestAppEvent(Guid eventId, DateTime occurredOn) : base(eventId, occurredOn) { }
    }

    public interface IRfService { }

    public abstract class RfAbstractService : IRfService { }

    public sealed class RfService : IRfService { }

    public sealed class RfOtherService { }
}
