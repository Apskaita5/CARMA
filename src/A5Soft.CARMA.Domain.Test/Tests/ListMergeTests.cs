using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ListMergeTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private DomainBindingList<OrderLine> ListWith(params string[] storedIds)
        {
            var list = new DomainBindingList<OrderLine>(_context);
            foreach (var id in storedIds) list.Add(TestData.StoredLine(_context, id));
            return list;
        }

        // the incoming (untrusted) children: a stored one by id, a new one optionally preset
        private OrderLine Incoming(string id, string name) => TestData.StoredLine(_context, id, name);

        private OrderLine IncomingNew(string name, string presetId = null)
        {
            var line = TestData.NewLine(_context, name);
            if (null != presetId) line.Preset(presetId);
            return line;
        }

        private static void MergeLine(OrderLine target, OrderLine source)
        {
            target.Name = source.Name;
            if (target.IsNew && null != source.Id) target.Preset(source.Id.Key);
        }

        [Fact]
        public void Merge_ExistingGiven_Merged()
        {
            var list = ListWith("a1");
            var existing = list[0];

            list.Merge(new List<OrderLine> { Incoming("a1", "renamed") }, MergeLine);

            Assert.Same(existing, Assert.Single(list));
            Assert.Equal("renamed", existing.Name);
        }

        [Fact]
        public void Merge_ExistingNotGiven_RemovedUnlessRemoveDisallowed()
        {
            var list = ListWith("a1", "a2");
            var kept = ListWith("b1");
            kept.AllowRemove = false;

            list.Merge(new List<OrderLine> { Incoming("a2", "x") }, MergeLine);
            kept.Merge(new List<OrderLine>(), MergeLine);

            Assert.Equal("a2", Assert.Single(list).Id.Key);
            Assert.Equal("a1", Assert.Single(list.DeletedList).Id.Key);
            Assert.Single(kept);
        }

        [Fact]
        public void Merge_New_CreatedByFactory_Committed()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            list.Merge(new List<OrderLine> { IncomingNew("n1"), IncomingNew("n2") }, MergeLine);
            ((ICancelAddNew)list).CancelNew(list.Count - 1);

            Assert.Equal(new[] { "n1", "n2" }, list.Select(l => l.Name).ToArray());
        }

        [Fact]
        public void Merge_New_AllowNewFalse_Ignored()
        {
            var list = ListWith("a1");
            list.AllowNew = false;

            list.Merge(new List<OrderLine> { Incoming("a1", "x"), IncomingNew("n1") }, MergeLine);

            Assert.Single(list);
        }

        [Fact]
        public void Merge_LocalNewChildren_Removed()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            list.Add(TestData.NewLine(_context, "local"));

            list.Merge(new List<OrderLine> { IncomingNew("in1"), IncomingNew("in2") }, MergeLine);

            Assert.Equal(new[] { "in1", "in2" }, list.Select(l => l.Name).ToArray());
            Assert.Empty(list.DeletedList);
        }

        [Fact]
        public void Merge_NewWithoutFactory_ThrowsBeforeChange()
        {
            var list = ListWith("a1", "a2");
            list.ChildFactory = null;

            Assert.Throws<InvalidOperationException>(() => list.Merge(new List<OrderLine> { IncomingNew("n") }, MergeLine));
            Assert.Equal(2, list.Count);
        }

        [Fact]
        public void Merge_NullArgumentsOrChild_Throw()
        {
            var list = ListWith("a1");

            Assert.Throws<ArgumentNullException>(() => list.Merge<OrderLine>(null, MergeLine));
            Assert.Throws<ArgumentNullException>(() => list.Merge(new List<OrderLine>(), null));
            Assert.Throws<ArgumentException>(() => list.Merge(new List<OrderLine> { null }, MergeLine));
        }

        [Fact]
        public void Merge_ExistingWithoutId_Throws()
        {
            var list = ListWith("a1");

            Assert.Throws<InvalidOperationException>(() => list.Merge(new List<OrderLineWithoutId>
                { new OrderLineWithoutId() }, (t, s) => { }));
        }

        [Fact]
        public void Merge_IdTwice_Throws()
        {
            var list = ListWith("a1");

            Assert.Throws<InvalidOperationException>(() => list.Merge(new List<OrderLine>
                { Incoming("a1", "x"), Incoming("A1", "y") }, MergeLine));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Merge_NewPresetOfExisting_Throws_KeptOrRemoved(bool existingGiven)
        {
            var list = ListWith("h1", "h2");
            var incoming = new List<OrderLine> { IncomingNew("n", presetId: "h1") };
            if (existingGiven) incoming.Add(Incoming("h1", "kept"));

            Assert.Throws<InvalidOperationException>(() => list.Merge(incoming, MergeLine));
            Assert.Equal(2, list.Count);
        }

        [Fact]
        public void Merge_NewPresetOfDeleted_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            list.RestoreDeleted(new[] { TestData.StoredLine(_context, "g1") });

            Assert.Throws<InvalidOperationException>(() => list.Merge(new List<OrderLine> { IncomingNew("n", "g1") }, MergeLine));
        }

        [Fact]
        public void Merge_UnknownExistingId_Ignored()
        {
            var list = ListWith("a1");

            list.Merge(new List<OrderLine> { Incoming("a1", "x"), Incoming("zz", "injected") }, MergeLine);

            Assert.Equal("a1", Assert.Single(list).Id.Key);
        }

        [Fact]
        public void Merge_AllChecksBeforeAnyChange()
        {
            var list = ListWith("a1", "a2");

            Assert.Throws<InvalidOperationException>(() => list.Merge(new List<OrderLine>
                { Incoming("a1", "renamed"), Incoming("a1", "again") }, MergeLine));

            Assert.Equal(2, list.Count);
            Assert.Equal("line", list[0].Name);
            Assert.Empty(list.DeletedList);
        }

        [Fact]
        public void Merge_NonEntityChildren_Throws()
        {
            var list = new DomainBindingList<AddressKid>(_context);

            Assert.Throws<InvalidOperationException>(() => list.Merge(new List<KidRef> { new KidRef() }, (t, s) => { }));
        }

        [Fact]
        public void Merge_PresetIdApplied_ByMergeChild()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            list.Merge(new List<OrderLine> { IncomingNew("n", "p9") }, MergeLine);

            var created = Assert.Single(list);
            Assert.True(created.IsNew);
            Assert.Equal("p9", created.Id.Key);
        }

        [Fact]
        public void Merge_RemovalsBeforeAdds()
        {
            var list = ListWith("r1");
            var events = new EventRecorder(list);

            list.Merge(new List<OrderLine> { IncomingNew("n") }, MergeLine);

            var listEvents = events.Of("List").ToList();
            var deleted = listEvents.FindIndex(e => e.StartsWith("List:ItemDeleted"));
            var added = listEvents.FindIndex(e => e.StartsWith("List:ItemAdded"));
            Assert.True(deleted >= 0 && added > deleted);
        }

        /// <summary>
        /// An incoming child that claims to be stored but has no identity.
        /// </summary>
        public sealed class OrderLineWithoutId : IDomainEntity<OrderLine>
        {
            public DomainEntityIdentity<OrderLine> Id => null;

            public bool IsNew => false;
        }
    }
}
