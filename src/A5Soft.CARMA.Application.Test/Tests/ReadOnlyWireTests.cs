using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Application.Tests.Fixtures;
using A5Soft.CARMA.Application.Tests.Fixtures.Conventions;
using A5Soft.CARMA.Domain;
using Newtonsoft.Json;
using Xunit;

namespace A5Soft.CARMA.Application.Tests
{
    /// <summary>
    /// Lookups and query results on the wire, through the data portal's serializer settings. The fixtures carry no
    /// files, so no file transfer context is needed (those types are internal).
    /// </summary>
    public class ReadOnlyWireTests
    {
        private static readonly JsonSerializerSettings Settings
            = DataPortalSerialization.GetSerializerSettings(DataPortalSerialization.PortalMessageMaxDepth);

        private static T RoundTrip<T>(object value) => JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(value, Settings), Settings);

        [Fact]
        public void RepositoryClass_ReadAsTheLookup()
        {
            var back = RoundTrip<ClientLookup>(new ClientLookupMap("c1", "Acme"));

            Assert.Equal(typeof(ClientLookup), back.GetType());
            Assert.Equal("c1", back.Id.Key);
            Assert.Equal("Acme", back.Name);
        }

        [Fact]
        public void StoredCalculatedValue_Travels_NotRecalculated()
        {
            var sent = new InvoiceRowMap("i1", "N1", 100m);

            var back = RoundTrip<InvoiceRow>(sent);

            Assert.True(sent.WasCalculated());
            Assert.Equal(21m, back.Vat);
            Assert.Equal(121m, back.Gross);
            Assert.False(back.WasCalculated());
        }

        [Fact]
        public void LookupCache_RoundTrip_SameItemsInOrder()
        {
            var sent = new LookupCache<Client, ClientLookup>(new ClientLookup[] { new ClientLookupMap("c2"), new ClientLookupMap("c1") });

            var back = RoundTrip<LookupCache<Client, ClientLookup>>(sent);

            Assert.Equal(new[] { "c2", "c1" }, back.Select(l => l.Id.Key));
            Assert.NotNull(back.FindByKey("c1"));
        }

        [Fact]
        public void LookupCache_DuplicateIdsOnTheWire_Refused()
        {
            var json = JsonConvert.SerializeObject(new[] { new ClientLookupMap("c1"), new ClientLookupMap("c1") }, Settings);

            Assert.ThrowsAny<Exception>(() => JsonConvert.DeserializeObject<LookupCache<Client, ClientLookup>>(json, Settings));
        }

        [Fact]
        public void SingletonLookup_ReadOnlyAndImmutableCollections_RoundTrip()
        {
            var back = RoundTrip<TaxSettingsView>(new TaxSettingsViewMap("A", "B"));

            Assert.Equal(new[] { "A", "B" }, back.Codes);
            Assert.Equal(new[] { 21m, 9m }, back.Rates.Select(r => r.Rate));
        }

        [Fact]
        public void StoredPropertyMissingFromTheConstructor_Refused()
        {
            var ex = Assert.Throws<InvalidOperationException>(() =>
                JsonConvert.DeserializeObject<MissingStoredRow>("{\"A\":\"a\",\"B\":\"b\"}", Settings));

            Assert.Contains("stored property B", ex.Message);
        }

        [Fact]
        public void TwoOrPublicSerializationConstructors_Refused()
        {
            Assert.Throws<InvalidOperationException>(() => JsonConvert.DeserializeObject<TwoCtorsRow>("{}", Settings));
            Assert.Throws<InvalidOperationException>(() => JsonConvert.DeserializeObject<PublicCtorRow>("{}", Settings));
        }

        [Fact]
        public void ParameterWithoutAProperty_Refused_NamingIt()
        {
            var ex = Assert.Throws<InvalidOperationException>(() => JsonConvert.DeserializeObject<OrphanParameterRow>("{}", Settings));

            Assert.Contains("rate", ex.Message);
        }

        public class TwoCtorsRow : QueryResultItemBase
        {
            protected TwoCtorsRow() { }
            [SerializationConstructor] private TwoCtorsRow(string a) { A = a; }
            [SerializationConstructor] private TwoCtorsRow(string a, int b) { A = a; }
            public string A { get; protected set; }
            public override bool Match(string searchString) => true;
        }

        public class PublicCtorRow : QueryResultItemBase
        {
            protected PublicCtorRow() { }
            [SerializationConstructor] public PublicCtorRow(string a) { A = a; }
            public string A { get; protected set; }
            public override bool Match(string searchString) => true;
        }

        public class OrphanParameterRow : QueryResultItemBase
        {
            protected OrphanParameterRow() { }
            [SerializationConstructor] private OrphanParameterRow(string a, decimal rate) { A = a; }
            public string A { get; protected set; }
            public override bool Match(string searchString) => true;
        }
    }
}
