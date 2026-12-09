using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class NoStaticDomainStateRuleTests
    {
        private static ConventionReport Run(params System.Type[] types) => ConventionRun.Run(CarmaRules.NoStaticDomainState, types);

        [Fact]
        public void StaticFieldNotReadonly_Error()
        {
            var violation = Run(typeof(CvStatic)).Single(v => v.Path == "_counter");

            Assert.Equal("is a static field that is not readonly: it is shared by every user and tenant on a server",
                violation.Message);
            Assert.Equal(ConventionSeverity.Error, violation.Severity);
        }

        [Fact]
        public void ReadonlyOfAMutableType_Error()
        {
            Assert.Equal("is a static field of a mutable type (List`1): its content is shared by every user and tenant on a " +
                "server", Run(typeof(CvStatic)).Single(v => v.Path == "Cache").Message);
        }

        [Fact]
        public void ReadonlyOfAnImmutableType_None()
        {
            Assert.DoesNotContain(Run(typeof(CvStatic)), v => v.Path == "Prefix");
        }

        [Fact]
        public void Constant_None()
        {
            Assert.Equal(new[] { "Cache", "_counter" }, Run(typeof(CvStatic)).Select(v => v.Path).OrderBy(p => p, System.StringComparer.Ordinal));
        }

        [Fact]
        public void SuppressionInAPlugin_StillReported_AndTheSuppressionIsAnError()
        {
            var rule = DomainConventions.Rules.Single(r => r.Name == CarmaRules.NoStaticDomainState);
            var plugin = DomainConventions.Run("plugin", new PluginContext(new[] { typeof(CvStaticSuppressed) }), new[] { rule });
            var app = ConventionRun.Run(CarmaRules.NoStaticDomainState, typeof(CvStaticSuppressed));

            Assert.Equal(new[]
            {
                "CvStaticSuppressed._counter: is a static field that is not readonly: it is shared by every user and tenant " +
                "on a server [Carma.NoStaticDomainState, Error]",
                "CvStaticSuppressed._counter: suppresses security rule Carma.NoStaticDomainState, which a plugin cannot: " +
                "the suppression is ignored [Carma.NoStaticDomainState, Error]"
            }, ConventionRun.Describe(plugin));
            Assert.Empty(app);
            Assert.Single(app.Suppressed);
        }
    }
}
