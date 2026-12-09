using System;
using System.Collections.Generic;
using System.Reflection;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Validation
{
    // the checks of the context a rule base is given: the messages an app developer sees when a rule is wired wrong
    public class RuleBaseArgumentTests
    {
        private static readonly IMetadataProvider Metadata = new DefaultMetadataProvider();

        public sealed class Context : IValidationContext
        {
            public object Instance { get; set; }
            public IPropertyMetadata PropertyMetadata { get; set; }
            public IEntityMetadata EntityMetadata { get; set; }
            public IRuleMetadata RuleMetadata { get; set; }
        }

        private static Context PropertyContext()
        {
            var entity = Metadata.GetEntityMetadata(typeof(VdCounting));
            return new Context
            {
                Instance = new VdCounting { Name = "x" },
                EntityMetadata = entity,
                PropertyMetadata = entity.GetPropertyMetadata(nameof(VdCounting.Name)),
                RuleMetadata = new CountingAttribute()
            };
        }

        private static Context EntityContext()
            => new Context
            {
                Instance = new VdPocoPeriod(),
                EntityMetadata = Metadata.GetEntityMetadata(typeof(VdPocoPeriod)),
                RuleMetadata = new PeriodOrderAttribute()
            };

        public static IEnumerable<object[]> BrokenPropertyContexts() => new List<object[]>
        {
            new object[] { "PropertyMetadata", (Action<Context>)(c => c.PropertyMetadata = null) },
            new object[] { "RuleMetadata", (Action<Context>)(c => c.RuleMetadata = null) },
            new object[] { "Instance", (Action<Context>)(c => c.Instance = null) },
            new object[] { "EntityMetadata", (Action<Context>)(c => c.EntityMetadata = null) },
            new object[] { "is not of type", (Action<Context>)(c => c.RuleMetadata = new ReportingAttribute()) }
        };

        [Fact]
        public void PropertyRule_NullContext_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new CountingRule().GetValidationResult(null));
        }

        [Theory]
        [MemberData(nameof(BrokenPropertyContexts))]
        public void PropertyRule_ContextIncomplete_ThrowsNamingWhat(string named, Action<Context> breakIt)
        {
            var context = PropertyContext();
            breakIt(context);

            var thrown = Assert.Throws<ArgumentException>(() => new CountingRule().GetValidationResult(context));

            Assert.Contains(named, thrown.Message);
            Assert.Equal("context", thrown.ParamName);
        }

        [Fact]
        public void PropertyRule_ValueOfAnotherTypeThanTheMetadata_Throws()
        {
            var context = PropertyContext();
            context.PropertyMetadata = FakeProperty.Create(typeof(int), "text");

            var thrown = Assert.Throws<ArgumentException>(() => new CountingRule().GetValidationResult(context));

            Assert.Contains("does not match metadata (System.Int32)", thrown.Message);
        }

        [Fact]
        public void PropertyRule_DBNull_IsNull_NotCheckedWhenNullIsValid()
        {
            var rule = new CountingRule();
            var context = PropertyContext();
            context.PropertyMetadata = FakeProperty.Create(typeof(string), DBNull.Value);

            var result = rule.GetValidationResult(context);

            Assert.Null(result);
            Assert.Equal(0, rule.Calls);
        }

        [Fact]
        public void PropertyRule_Valid_Checked()
        {
            var rule = new CountingRule();

            Assert.Null(rule.GetValidationResult(PropertyContext()));
            Assert.Equal(1, rule.Calls);
        }

        public static IEnumerable<object[]> BrokenEntityContexts() => new List<object[]>
        {
            new object[] { "RuleMetadata", (Action<Context>)(c => c.RuleMetadata = null) },
            new object[] { "Instance", (Action<Context>)(c => c.Instance = null) },
            new object[] { "EntityMetadata", (Action<Context>)(c => c.EntityMetadata = null) },
            new object[] { "RuleMetadata property", (Action<Context>)(c => c.RuleMetadata = new AnyChangeAttribute()) },
            new object[] { "Entity instance", (Action<Context>)(c => c.Instance = new VdCounting()) }
        };

        [Fact]
        public void EntityRule_NullContext_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new PeriodOrderRule().GetValidationResult(null));
        }

        [Fact]
        public void EntityRule_Valid_Checked()
        {
            var rule = new PeriodOrderRule();

            Assert.Null(rule.GetValidationResult(EntityContext()));
            Assert.Equal(1, rule.Runs);
        }

        [Theory]
        [MemberData(nameof(BrokenEntityContexts))]
        public void EntityRule_ContextIncompleteOrOfOtherTypes_ThrowsNamingWhat(string named, Action<Context> breakIt)
        {
            var context = EntityContext();
            breakIt(context);

            var thrown = Assert.Throws<ArgumentException>(() => new PeriodOrderRule().GetValidationResult(context));

            Assert.Contains(named, thrown.Message);
            Assert.Equal("context", thrown.ParamName);
        }

        /// <summary>
        /// Property metadata of a given type and value; any other member throws.
        /// </summary>
        public class FakeProperty : DispatchProxy
        {
            private Type _type;
            private object _value;

            public static IPropertyMetadata Create(Type type, object value)
            {
                var proxy = DispatchProxy.Create<IPropertyMetadata, FakeProperty>();
                var fake = (FakeProperty)(object)proxy;
                fake._type = type;
                fake._value = value;
                return proxy;
            }

            protected override object Invoke(MethodInfo targetMethod, object[] args)
            {
                switch (targetMethod.Name)
                {
                    case "get_PropertyType": return _type;
                    case "get_Name": return "Name";
                    case "GetValue": return _value;
                    default: throw new NotSupportedException(targetMethod.Name);
                }
            }
        }
    }
}
