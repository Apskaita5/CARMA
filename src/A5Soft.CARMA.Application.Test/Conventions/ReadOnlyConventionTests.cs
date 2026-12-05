using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Application.Conventions;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Fixtures.Conventions;
using A5Soft.CARMA.Domain.Conventions;
using Xunit;

namespace A5Soft.CARMA.Application.Tests.Conventions
{
    /// <summary>
    /// The application's read-only conventions over this test assembly, validated once. Each test asserts only on its
    /// own rule and subject. The IL-based checks depend on how the test assembly is built: run the suite in Debug and in
    /// Release (dotnet test -c Release) to cover both.
    /// </summary>
    public class ReadOnlyConventionTests
    {
        private static readonly Lazy<ConventionReport> Report = new Lazy<ConventionReport>(() =>
        {
            var options = new ConventionOptions();
            options.Samples.For<FactorySampledRow>(() => new FactorySampledRowMap());
            return CarmaConventions.Validate(typeof(ReadOnlyConventionTests).Assembly, options);
        });

        private static List<ConventionViolation> Of(string rule, Type subject)
            => Report.Value.For(rule).Where(v => v.Subject == subject).ToList();

        private static ConventionViolation Error(string rule, Type subject)
        {
            var violation = Assert.Single(Of(rule, subject));
            Assert.Equal(ConventionSeverity.Error, violation.Severity);
            return violation;
        }

        private static ConventionViolation Warning(string rule, Type subject)
        {
            var violation = Assert.Single(Of(rule, subject));
            Assert.Equal(ConventionSeverity.Warning, violation.Severity);
            return violation;
        }

        #region Carma.ClientCaching

        [Theory]
        [InlineData(typeof(ClientLookup))]
        [InlineData(typeof(TaxSettingsView))]
        [InlineData(typeof(UncachedClientLookup))]
        public void LifetimeOnALookupOrASingletonLookup_Fine(Type type)
        {
            Assert.Empty(Of(CarmaRules.ClientCaching, type));
        }

        [Theory]
        [InlineData(typeof(CachedRow))]
        [InlineData(typeof(CachedSummary))]
        [InlineData(typeof(CachedDomainObject))]
        public void LifetimeOnAnythingElse_Error(Type type)
        {
            Assert.Contains("[ClientCacheLifetime]", Error(CarmaRules.ClientCaching, type).Message);
        }

        [Theory]
        [InlineData(typeof(QueryTaxViewAsQuery))]
        [InlineData(typeof(FindTaxViewAsQuery))]
        public void SingletonLookupFetchedAsAQuery_Error(Type type)
        {
            Assert.Contains("SingletonLookupUseCaseBase", Error(CarmaRules.ClientCaching, type).Message);
        }

        [Fact]
        public void SingletonLookupUseCase_Fine()
        {
            Assert.Empty(Of(CarmaRules.ClientCaching, typeof(GetTaxSettingsView)));
        }

        [Fact]
        public void SingletonLookupOfAnUpdatedSingleton_NoWarning()
        {
            Assert.Empty(Of(CarmaRules.ClientCaching, typeof(PlainTaxView)));
        }

        [Fact]
        public void SingletonLookupOfASingletonNoUseCaseUpdates_Warning()
        {
            Assert.Contains("OrphanSettings", Warning(CarmaRules.ClientCaching, typeof(OrphanSettingsView)).Message);
        }

        [Theory]
        [InlineData(typeof(ContactLookup))]
        [InlineData(typeof(TaxRateLookup))]
        public void LookupsOfChangedEntitiesAndTheirChildren_NoWarning(Type type)
        {
            Assert.Empty(Of(CarmaRules.ClientCaching, type));
        }

        [Fact]
        public void LookupOfAnEntityNoUseCaseChanges_Warning_UnlessUncachedOrARepositoryClass()
        {
            Assert.Contains("Invoice", Warning(CarmaRules.ClientCaching, typeof(InvoiceLookup)).Message);
            Assert.Empty(Of(CarmaRules.ClientCaching, typeof(UncachedInvoiceLookup)));
            Assert.Empty(Of(CarmaRules.ClientCaching, typeof(InvoiceLookupMap)));
        }

        [Fact]
        public void InvalidationOverrideCallingTheBase_NoWarning()
        {
            Assert.Empty(Of(CarmaRules.ClientCaching, typeof(UpdateClientWithExtra)));
        }

        [Theory]
        [InlineData(typeof(UpdateClientNoBase))]
        [InlineData(typeof(DeleteClientNoBase))]
        public void InvalidationOverrideWithoutTheBase_Warning(Type type)
        {
            var warning = Warning(CarmaRules.ClientCaching, type);

            Assert.Equal("InvalidateClientCache", warning.Path);
            Assert.Contains("base.InvalidateClientCache()", warning.Message);
        }

        #endregion

        #region Carma.LookupDeclared

        [Fact]
        public void FetchingDeclaredLookupsOnly_Fine()
        {
            Assert.Empty(Of(CarmaRules.LookupDeclared, typeof(DeclaredFetcher)));
        }

        [Theory]
        [InlineData(typeof(SyncUndeclared))]
        [InlineData(typeof(AsyncUndeclared))]
        [InlineData(typeof(LambdaUndeclared))]
        [InlineData(typeof(LocalFunctionUndeclared))]
        [InlineData(typeof(DerivedFromContactAware))]
        public void FetchingAnUndeclaredLookup_Error(Type type)
        {
            Assert.Contains("ContactLookup", Error(CarmaRules.LookupDeclared, type).Message);
        }

        [Fact]
        public void FetchingThroughAGenericHelper_NotJudged()
        {
            Assert.Empty(Of(CarmaRules.LookupDeclared, typeof(GenericHelperFetcher)));
        }

        [Fact]
        public void DeclaredButNeverFetched_Warning()
        {
            Assert.Contains("ClientLookup", Warning(CarmaRules.LookupDeclared, typeof(NeverFetches)).Message);
        }

        [Fact]
        public void NoUseCaseInterfaceOrAbstractOrOpenGeneric_Skipped()
        {
            Assert.Empty(Of(CarmaRules.LookupDeclared, typeof(NoUseCaseInterface)));
            Assert.Empty(Of(CarmaRules.LookupDeclared, typeof(ContactAwareUseCaseBase)));
            Assert.Empty(Of(CarmaRules.LookupDeclared, typeof(OpenGenericFetcher<>)));
        }

        [Fact]
        public void Suppressed_MovedToSuppressed()
        {
            Assert.Empty(Of(CarmaRules.LookupDeclared, typeof(SuppressedUndeclared)));
            Assert.Contains(Report.Value.For(CarmaRules.LookupDeclared).Suppressed,
                s => s.Violation.Subject == typeof(SuppressedUndeclared));
        }

        #endregion

        #region Carma.ReadOnlyRoundTrip

        [Theory]
        [InlineData(typeof(ClientLookup))]
        [InlineData(typeof(InvoiceRow))]
        [InlineData(typeof(TaxSettingsView))]
        [InlineData(typeof(ImmutableCollectionsView))]
        [InlineData(typeof(BoolSwapRow))]
        public void CorrectTypes_AndTheBoolSwapLimit_NoViolation(Type type)
        {
            Assert.Empty(Of(CarmaRules.ReadOnlyRoundTrip, type));
        }

        [Fact]
        public void SwappedParameters_ErrorOnEachProperty()
        {
            var violations = Of(CarmaRules.ReadOnlyRoundTrip, typeof(SwappedLookup));

            Assert.Equal(new[] { "Code", "Name" }, violations.Select(v => v.Path).OrderBy(p => p));
            Assert.All(violations, v => Assert.Contains("is not set to its serialization constructor parameter", v.Message));
        }

        [Fact]
        public void UnassignedParameter_Error()
        {
            var violation = Error(CarmaRules.ReadOnlyRoundTrip, typeof(UnassignedRow));

            Assert.Equal("Quantity", violation.Path);
            Assert.Contains("holds 0", violation.Message);
        }

        [Fact]
        public void SwappedEnumParameters_ErrorOnEach()
        {
            Assert.Equal(2, Of(CarmaRules.ReadOnlyRoundTrip, typeof(EnumSwapRow)).Count);
        }

        [Fact]
        public void RegisteredSampleFactory_ConstructorNotChecked_RoundTripStillRuns()
        {
            var violation = Error(CarmaRules.ReadOnlyRoundTrip, typeof(FactorySampledRow));

            Assert.Contains("changes in the round trip", violation.Message);
        }

        [Fact]
        public void ConstructorThrowingWithTheSamples_Warning()
        {
            Assert.Contains("threw", Warning(CarmaRules.ReadOnlyRoundTrip, typeof(ThrowingCtorRow)).Message);
        }

        [Fact]
        public void ParameterThatCannotBeSampled_Warning()
        {
            Assert.Contains("ConventionOptions.Samples", Warning(CarmaRules.ReadOnlyRoundTrip, typeof(InterfaceParamRow)).Message);
        }

        [Fact]
        public void StoredPropertyMissingFromTheConstructor_Error()
        {
            Assert.Contains("cannot make the round trip", Error(CarmaRules.ReadOnlyRoundTrip, typeof(MissingStoredRow)).Message);
        }

        #endregion

        #region Carma.LookupShape and the moved sample generator

        [Fact]
        public void DeclaredLookups_Fine()
        {
            Assert.Empty(Of(CarmaRules.LookupShape, typeof(ClientLookup)));
            Assert.Empty(Of(CarmaRules.LookupShape, typeof(ContactLookup)));
        }

        [Fact]
        public void LookupWithAnObjectProperty_Error()
        {
            Assert.NotEmpty(Of(CarmaRules.LookupShape, typeof(ObjectPropertyLookup)));
        }

        [Fact]
        public void LookupWithoutASerializationConstructor_Error()
        {
            Assert.Contains(Of(CarmaRules.LookupShape, typeof(NoCtorShapeLookup)), v => v.Message.Contains("SerializationConstructor"));
        }

        [Fact]
        public void DtoRoundTrip_StillPasses_WithTwoFieldsOfOneEnum()
        {
            Assert.Empty(Of(CarmaRules.DtoRoundTrip, typeof(Ticket)));
        }

        #endregion
    }
}
