using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups;
using A5Soft.CARMA.Domain.Tests.Fixtures.Lookups.Bad;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.LookupTests
{
    /// <summary>
    /// Carma.ReadOnlyShape over one fixture type at a time. The getter IL check depends on how the test assembly is
    /// built: run the suite in Debug and in Release (dotnet test -c Release) to cover both.
    /// </summary>
    public class ReadOnlyShapeConventionTests
    {
        private static ConventionReport Run(IReadOnlyList<Type> types, ConventionScope scope)
        {
            var rule = DomainConventions.Rules.Single(r => r.Name == CarmaRules.ReadOnlyShape);
            return DomainConventions.Run("ReadOnlyShape", new ScopedContext(types, scope), new[] { rule });
        }

        private static List<ConventionViolation> Check(Type type, ConventionScope scope = ConventionScope.UnitTest)
            => Run(new[] { type }, scope).Where(v => v.Subject == type).ToList();

        private static ConventionViolation Single(Type type, string path)
        {
            var violation = Assert.Single(Check(type));
            Assert.Equal(path, violation.Path);
            Assert.Equal(ConventionSeverity.Error, violation.Severity);
            return violation;
        }

        // a context for a chosen scope: ConventionContext.For always creates the unit-test scope
        private sealed class ScopedContext : ConventionContext
        {
            public ScopedContext(IReadOnlyList<Type> types, ConventionScope scope)
                : base(Array.Empty<Assembly>(), types, types.Where(IsMetadataType).ToList(),
                    types.Where(t => t.IsEnum).ToList(), new ConventionOptions(), scope) { }
        }

        [Theory]
        [InlineData(typeof(ClientLookup))]
        [InlineData(typeof(TaxRateLookup))]
        [InlineData(typeof(InvoiceRow))]
        [InlineData(typeof(InvoiceSummary))]
        [InlineData(typeof(InvoiceDetails))]
        [InlineData(typeof(TaxSettingsView))]
        [InlineData(typeof(ClientWithContactsLookup))]
        [InlineData(typeof(ClientLookupMap))]
        [InlineData(typeof(CalculatedRow))]
        [InlineData(typeof(TwoFieldGetterRow))]
        public void CleanTypes_NoViolations(Type type)
        {
            Assert.Empty(Check(type));
        }

        [Fact]
        public void Sealed_Reported()
        {
            Assert.Contains("is sealed", Single(typeof(SealedLookup), string.Empty).Message);
        }

        [Fact]
        public void PublicConstructor_Reported()
        {
            Single(typeof(PublicCtorLookup), ".ctor");
        }

        [Theory]
        [InlineData(typeof(NoParameterlessLookup))]
        [InlineData(typeof(PrivateParameterlessLookup))]
        public void NoProtectedParameterlessConstructor_Reported(Type type)
        {
            Assert.Contains("protected parameterless", Single(type, string.Empty).Message);
        }

        [Fact]
        public void NoSerializationConstructor_Reported()
        {
            Assert.Contains("no [SerializationConstructor]", Single(typeof(NoSerializationCtorLookup), string.Empty).Message);
        }

        [Fact]
        public void NonPrivateSerializationConstructor_Reported()
        {
            Assert.Contains("not private", Single(typeof(ProtectedSerializationCtorLookup), ".ctor").Message);
        }

        [Fact]
        public void PublicField_Reported()
        {
            Single(typeof(PublicFieldLookup), "Name");
        }

        [Theory]
        [InlineData(typeof(PublicSetterLookup))]
        [InlineData(typeof(PublicSetterRow))]
        public void PublicSetter_Reported(Type type)
        {
            Assert.Contains("public setter", Single(type, "Name").Message);
        }

        [Fact]
        public void LookupCalculatedProperty_Reported()
        {
            Assert.Contains("no calculated properties", Single(typeof(CalculatedLookup), "HasName").Message);
        }

        [Fact]
        public void LookupPrivateSetter_Reported()
        {
            Assert.Contains("private setter", Single(typeof(PrivateSetterLookup), "Name").Message);
        }

        [Fact]
        public void LookupNonPublicHelperProperty_NotReported()
        {
            // ClientWithContactsLookup has a private calculated helper property (B78)
            Assert.Empty(Check(typeof(ClientWithContactsLookup)));
        }

        [Theory]
        [InlineData(typeof(MissingProtectedValueRow))]
        [InlineData(typeof(MissingAutoGetterRow))]
        public void StoredValueMissingFromTheConstructor_Reported(Type type)
        {
            Assert.Contains("serialization constructor has no parameter", Single(type, "B").Message);
        }

        [Fact]
        public void GetterReturningAField_MissingFromTheConstructor_ReportedInUnitTestsOnly()
        {
            Assert.Contains("returns a field", Single(typeof(MissingFieldGetterRow), "Vat").Message);
            Assert.Empty(Check(typeof(MissingFieldGetterRow), ConventionScope.Startup));
        }

        [Theory]
        [InlineData(typeof(MissingIdLookup))]
        [InlineData(typeof(MissingIdRow))]
        public void InheritedIdMissingFromTheConstructor_Reported(Type type)
        {
            Single(type, "Id");
        }

        [Fact]
        public void RepositoryClassWithAPublicMember_Reported()
        {
            Assert.Contains("repository's derived", Single(typeof(LeakyClientLookupMap), "Rename").Message);
        }

        [Fact]
        public void VariantOfAConcreteLookup_OneAccurateError()
        {
            var violation = Single(typeof(VatClientLookup), string.Empty);

            Assert.Contains("derives from the concrete lookup ClientLookup", violation.Message);
            Assert.Contains("abstract base", violation.Message);
            Assert.DoesNotContain("repository's derived lookup", violation.Message);
        }

        [Fact]
        public void NestedLookupOfAChildEntity_NotReported()
        {
            Assert.Empty(Check(typeof(ClientWithContactsLookup)));
        }

        [Theory]
        [InlineData(typeof(JoinedLookup), "Client")]
        [InlineData(typeof(JoinedListLookup), "Clients")]
        public void NestedLookupOfAnotherEntity_Reported(Type type, string path)
        {
            Assert.Contains("not a child entity", Single(type, path).Message);
        }

        [Fact]
        public void NestedLookupsOfAnotherEntityInAnArray_ReportedBesidesTheMutableArray()
        {
            var violations = Check(typeof(JoinedArrayLookup));

            Assert.Equal(2, violations.Count);
            Assert.Contains(violations, v => v.Path == "Clients" && v.Message.Contains("not a child entity"));
            Assert.Contains(violations, v => v.Path == "Clients" && v.Message.Contains("mutable type"));
        }

        [Theory]
        [InlineData(typeof(MutableListLookup))]
        [InlineData(typeof(ArrayLookup))]
        public void LookupWithAMutableCollection_Reported(Type type)
        {
            Assert.Contains("mutable type", Single(type, "Tags").Message);
        }

        [Fact]
        public void LookupWithAMutableClass_Reported()
        {
            Single(typeof(MutableClassLookup), "Box");
        }

        [Fact]
        public void SingletonLookupWithReadOnlyAndImmutableCollections_NotReported()
        {
            Assert.Empty(Check(typeof(TaxSettingsView)));
        }

        [Fact]
        public void RowSharedThroughASingletonLookup_ItsMutablePropertyReported()
        {
            var report = Run(new[] { typeof(SettingsWithMutableRow), typeof(MutableRow) }, ConventionScope.UnitTest);

            var violation = Assert.Single(report.Where(v => v.Subject == typeof(MutableRow)));
            Assert.Equal("Tags", violation.Path);
            Assert.Empty(report.Where(v => v.Subject == typeof(SettingsWithMutableRow)));
        }

        [Fact]
        public void RowOfAnOrdinaryResult_NotChecked()
        {
            var report = Run(new[] { typeof(ResultWithMutableRow), typeof(MutableRow) }, ConventionScope.UnitTest);

            Assert.Empty(report);
        }

        [Fact]
        public void FrameworkTypes_NeverReported()
        {
            var types = new[] { typeof(LookupBase<Client>), typeof(QueryResultBase), typeof(QueryResultItemBase),
                typeof(EntityQueryResultBase<Invoice>), typeof(EntityQueryResultItemBase<Invoice>),
                typeof(SingletonLookupBase<TaxSettings>) };

            Assert.Empty(Run(types, ConventionScope.UnitTest));
        }

        [Fact]
        public void Suppressed_OnTheTypeAndOnAMember()
        {
            var onType = Run(new[] { typeof(SuppressedLookup) }, ConventionScope.UnitTest);
            var onMember = Run(new[] { typeof(SuppressedMemberLookup) }, ConventionScope.UnitTest);

            Assert.Empty(onType);
            Assert.NotEmpty(onType.Suppressed);
            Assert.Empty(onMember);
            Assert.Single(onMember.Suppressed);
        }
    }
}
