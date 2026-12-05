using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ListDeletedTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private DomainBindingList<OrderLine> ListWith(params string[] storedIds)
        {
            var list = new DomainBindingList<OrderLine>(_context);
            foreach (var id in storedIds) list.Add(TestData.StoredLine(_context, id));
            return list;
        }

        [Fact]
        public void DeletedList_ReadOnly()
        {
            var list = ListWith("a1");
            list.RemoveAt(0);

            Assert.False(list.DeletedList is IList<OrderLine> writable && !writable.IsReadOnly);
            Assert.Single(list.DeletedList);
        }

        [Fact]
        public void IsDirty_DeletedChild_True_RemovedNewChildNot()
        {
            var withDeleted = ListWith("a1");
            var withRemovedNew = new DomainBindingList<OrderLine>(_context);
            var fresh = new OrderLine(_context);
            withRemovedNew.Add(fresh);

            withDeleted.RemoveAt(0);
            withRemovedNew.Remove(fresh);

            Assert.True(withDeleted.IsDirty);
            Assert.False(withRemovedNew.IsDirty);
        }

        [Fact]
        public void ContainsNewData_DeletedChild_True()
        {
            var list = ListWith("a1");

            list.RemoveAt(0);

            Assert.True(list.ContainsNewData);
        }

        [Fact]
        public void IsValid_IgnoresDeletedChildren()
        {
            var list = ListWith("a1");
            var line = list[0];
            line.Name = "";
            Assert.False(list.IsValid);

            list.Remove(line);

            Assert.True(list.IsValid);
        }

        [Fact]
        public void ContainsDeleted_ByReference()
        {
            var list = ListWith("a1");
            var line = list[0];
            list.Remove(line);

            Assert.True(list.ContainsDeleted(line));
            Assert.False(list.ContainsDeleted(TestData.StoredLine(_context, "a1")));
        }

        [Fact]
        public void Readd_RemovesFromDeleted_ChildNoLongerDeleted()
        {
            var list = ListWith("a1");
            var line = list[0];
            list.Remove(line);

            list.Insert(0, line);

            Assert.False(list.ContainsDeleted(line));
            Assert.False(line.IsDeleted);
        }

        [Fact]
        public void RestoreDeleted_MarksDeleted_ListDirty()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = TestData.StoredLine(_context, "a1");

            list.RestoreDeleted(new[] { line });

            Assert.True(line.IsDeleted);
            Assert.True(list.ContainsDeleted(line));
            Assert.True(list.IsDirty);
            Assert.Empty(list);
        }

        [Fact]
        public void DeletedChild_ToField_Throws()
        {
            var list = ListWith("a1");
            var line = list[0];
            list.Remove(line);
            var holder = new TwoFields(_context);

            Assert.Throws<InvalidOperationException>(() => holder.A = line);
        }

        [Fact]
        public void DeletedChild_ToOtherList_Throws()
        {
            var list = ListWith("a1");
            var line = list[0];
            list.Remove(line);
            var other = new DomainBindingList<OrderLine>(_context);

            Assert.Throws<InvalidOperationException>(() => other.Add(line));
        }

        [Fact]
        public void GetBrokenRulesTree_IgnoresDeletedChildren()
        {
            var list = ListWith("a1");
            var line = list[0];
            line.Name = "";
            list.Remove(line);

            var tree = list.GetBrokenRulesTree();

            Assert.Equal(0, tree.Count(RuleSeverity.Error));
        }
    }
}
