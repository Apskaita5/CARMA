using System;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ListIdentityTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private DomainBindingList<OrderLine> ListWith(params string[] storedIds)
        {
            var list = new DomainBindingList<OrderLine>(_context);
            foreach (var id in storedIds) list.Add(TestData.StoredLine(_context, id));
            return list;
        }

        [Fact]
        public void Add_SameStoredIdTwice_ThrowsCaseInsensitively()
        {
            var list = ListWith("d1");

            Assert.Throws<InvalidOperationException>(() => list.Add(TestData.StoredLine(_context, "D1")));
            Assert.Single(list);
        }

        [Fact]
        public void Add_NewPresetWithLiveId_Throws()
        {
            var list = ListWith("d1");

            Assert.Throws<InvalidOperationException>(() => list.Add(new OrderLine(_context).Preset("d1")));
        }

        [Fact]
        public void Add_StoredIdOfDeletedChild_Throws()
        {
            var list = ListWith("s1");
            list.RemoveAt(0);

            var ex = Assert.Throws<InvalidOperationException>(() => list.Add(TestData.StoredLine(_context, "s1")));

            Assert.Contains("deleted", ex.Message);
        }

        [Fact]
        public void Add_NewPresetWithDeletedId_Throws()
        {
            var list = ListWith("s1");
            list.RemoveAt(0);

            Assert.Throws<InvalidOperationException>(() => list.Add(new OrderLine(_context).Preset("s1")));
        }

        [Fact]
        public void Add_DeletedInstanceItself_PutBack_NotDeleted()
        {
            var list = ListWith("t1");
            var line = list[0];
            list.Remove(line);

            list.Add(line);

            Assert.Empty(list.DeletedList);
            Assert.False(line.IsDeleted);
            Assert.Same(list, line.Parent);
        }

        [Fact]
        public void Add_DeletedByOtherList_Throws_NewDeletedAccepted()
        {
            var first = ListWith("m1");
            var stored = first[0];
            first.Remove(stored);
            var fresh = new OrderLine(_context);
            first.Add(fresh);
            first.Remove(fresh);
            var second = new DomainBindingList<OrderLine>(_context);

            Assert.Throws<InvalidOperationException>(() => second.Add(stored));
            second.Add(fresh);

            Assert.Same(fresh, Assert.Single(second));
            Assert.False(fresh.IsDeleted);
        }

        [Fact]
        public void Add_NewWithoutId_NeverChecked()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            list.Add(new OrderLine(_context));
            list.Add(new OrderLine(_context));

            Assert.Equal(2, list.Count);
        }

        [Fact]
        public void Replace_SameIdOtherInstance_Throws_DifferentIdAccepted()
        {
            var list = ListWith("w1");

            Assert.Throws<InvalidOperationException>(() => list[0] = TestData.StoredLine(_context, "w1"));
            list[0] = TestData.StoredLine(_context, "w2");

            Assert.Equal("w2", list[0].Id.Key);
            Assert.Equal("w1", Assert.Single(list.DeletedList).Id.Key);
        }

        [Fact]
        public void SetIdAfterAdd_NotChecked()
        {
            // documented limit: an identity preset after the child was added is not checked
            var list = ListWith("a1");
            var line = new OrderLine(_context);
            list.Add(line);

            line.Preset("a1");

            Assert.Equal(2, list.Count(l => l.Id == new DomainEntityIdentity<OrderLine>("a1")));
        }

        [Fact]
        public void RestoreDeleted_LiveId_Throws()
        {
            var list = ListWith("u1");

            Assert.Throws<InvalidOperationException>(() => list.RestoreDeleted(new[] { TestData.StoredLine(_context, "u1") }));
        }

        [Fact]
        public void RestoreDeleted_IdTwiceInCall_OrAlreadyDeleted_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            list.RestoreDeleted(new[] { TestData.StoredLine(_context, "v2") });

            Assert.Throws<InvalidOperationException>(() => list.RestoreDeleted(new[]
                { TestData.StoredLine(_context, "v1"), TestData.StoredLine(_context, "V1") }));
            Assert.Throws<InvalidOperationException>(() => list.RestoreDeleted(new[] { TestData.StoredLine(_context, "v2") }));
        }

        [Fact]
        public void RestoreDeleted_NewOrWithParentOrNull_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var other = ListWith("p1");

            Assert.Throws<InvalidOperationException>(() => list.RestoreDeleted(new[] { new OrderLine(_context) }));
            Assert.Throws<InvalidOperationException>(() => list.RestoreDeleted(new[] { other[0] }));
            Assert.Throws<ArgumentException>(() => list.RestoreDeleted(new OrderLine[] { null }));
            Assert.Throws<ArgumentNullException>(() => list.RestoreDeleted(null));
        }

        [Fact]
        public void RestoreDeleted_AllCheckedBeforeAny()
        {
            var list = ListWith("q1");

            Assert.Throws<InvalidOperationException>(() => list.RestoreDeleted(new[]
                { TestData.StoredLine(_context, "q2"), TestData.StoredLine(_context, "q1") }));

            Assert.Empty(list.DeletedList);
        }

        [Fact]
        public void Identity_NonEntityChildren_NoChecks()
        {
            var list = new DomainBindingList<AddressKid>(_context);

            list.Add(new AddressKid(_context, "a"));
            list.Add(new AddressKid(_context, "a"));

            Assert.Equal(2, list.Count);
        }
    }
}
