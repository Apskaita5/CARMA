using System;
using System.Globalization;
using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class OptionsTests
    {
        [Fact]
        public void DisabledRule_NotSelected()
        {
            var options = new ConventionOptions();
            options.Disabled.Add(CarmaRules.UnboundedText.ToUpperInvariant());

            var selected = options.Select(DomainConventions.Rules, ConventionScope.UnitTest).Select(r => r.Name).ToList();

            Assert.DoesNotContain(CarmaRules.UnboundedText, selected);
            Assert.Contains(CarmaRules.DomainMetadata, selected);
        }

        [Fact]
        public void DisablingASecurityRule_Throws()
        {
            var options = new ConventionOptions();
            options.Disabled.Add(CarmaRules.NoStaticDomainState);

            var ex = Assert.Throws<InvalidOperationException>(() => options.Select(DomainConventions.Rules, ConventionScope.UnitTest));
            Assert.Contains("is a security rule, which cannot be disabled", ex.Message);
        }

        [Fact]
        public void TwoRulesWithOneName_Throw()
        {
            var options = new ConventionOptions();
            options.Rules.Add(new CvDuplicateNameRule());

            var ex = Assert.Throws<InvalidOperationException>(() => options.Select(DomainConventions.Rules, ConventionScope.UnitTest));
            Assert.Contains($"have the same name {CarmaRules.DomainMetadata}", ex.Message);
        }

        [Fact]
        public void CustomRuleFromTheOptions_Runs()
        {
            var options = new ConventionOptions();
            options.Rules.Add(new CvCustomRule());
            var context = ConventionContext.For(new[] { typeof(CvCorrect), typeof(CvOverride) }, options);

            var report = DomainConventions.Run("custom", context, options.Select(Array.Empty<IConventionRule>(), ConventionScope.UnitTest));

            Assert.Equal(new[] { "CvCorrect.: is checked by the app [App.Custom, Warning]" }, ConventionRun.Describe(report));
        }

        [Fact]
        public void StartupScope_SelectsOnlyStartupRules()
        {
            var names = new ConventionOptions().Select(DomainConventions.Rules, ConventionScope.Startup).Select(r => r.Name).ToList();

            Assert.Contains(CarmaRules.NoStaticDomainState, names);
            Assert.Contains(CarmaRules.DomainObjectShape, names);
            Assert.DoesNotContain(CarmaRules.DomainMetadata, names);
        }

        [Fact]
        public void Cultures_DefaultToTheCurrentUICulture()
        {
            var options = new ConventionOptions();

            Assert.Equal(new[] { CultureInfo.CurrentUICulture }, options.GetCultures());
            options.Cultures.Add(CultureInfo.GetCultureInfo("lt-LT"));
            options.Cultures.Add(CultureInfo.GetCultureInfo("lt-LT"));
            Assert.Equal(new[] { CultureInfo.GetCultureInfo("lt-LT") }, options.GetCultures());
            Assert.Throws<ArgumentException>(() => options.AsPlugin());
        }

        [Fact]
        public void FindRules_DeclaredRuleOfTheAssembly_Found()
        {
            var found = DomainConventions.FindRules(new[] { typeof(CvDeclaredRule).Assembly });

            Assert.Contains(found, r => r is CvDeclaredRule);
            Assert.Throws<ArgumentNullException>(() => DomainConventions.FindRules(null));
        }

        [Fact]
        public void ThrowingRule_ReportedAsAFailureOfTheRule()
        {
            var report = DomainConventions.Run("throwing", ConventionContext.For(new[] { typeof(CvCorrect) }),
                new IConventionRule[] { new CvThrowingRule() });

            Assert.Equal(new[] { "CvThrowingRule.: the rule failed: InvalidOperationException: broken rule [App.Throwing, Error]" },
                ConventionRun.Describe(report));
        }
    }
}
