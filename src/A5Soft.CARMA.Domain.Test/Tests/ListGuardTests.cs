using System;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    // the argument checks and no-ops of a list, and a list of stateful items that are not domain objects
    public class ListGuardTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void Constructors_NullArguments_Throw()
        {
            var order = new Order(_context);
            var list = new DomainBindingList<OrderLine>(order, nameof(Order.Lines), _context);

            Assert.Throws<ArgumentNullException>(() => new DomainBindingList<OrderLine>((IDomainContext)null));
            Assert.Throws<ArgumentNullException>(() => new DomainBindingList<OrderLine>(null, nameof(Order.Lines), _context));
            Assert.Throws<ArgumentNullException>(() => new DomainBindingList<OrderLine>(order, " ", _context));
            Assert.Throws<ArgumentNullException>(() => new DomainBindingList<OrderLine>(order, nameof(Order.Lines), null));
            Assert.Throws<ArgumentNullException>(() => new DomainBindingList<OrderLine>(null, order, l => l));
            Assert.Throws<ArgumentNullException>(() => new DomainBindingList<OrderLine>(list, order, null));
        }

        [Fact]
        public void Move_Null_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            Assert.Throws<ArgumentNullException>(() => list.MoveItemUp(null));
            Assert.Throws<ArgumentNullException>(() => list.MoveItemDown(null));
        }

        [Fact]
        public void MoveDown_NotInTheList_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            list.Add(TestData.NewLine(_context));

            Assert.Throws<InvalidOperationException>(() => list.MoveItemDown(TestData.NewLine(_context)));
        }

        [Fact]
        public void AddRange_Null_Throws()
        {
            var list = new DomainBindingList<OrderLine>(_context);

            Assert.Throws<ArgumentNullException>(() => list.AddRange(null));
            Assert.Throws<ArgumentNullException>(() => list.AddRange(null, raiseResetEvent: true));
        }

        [Fact]
        public void Replace_WithItself_NoChange_NoEvents()
        {
            var list = new DomainBindingList<OrderLine>(new DomainTestContext(BindingMode.Wpf));
            var line = TestData.StoredLine(_context, "a");
            list.Add(line);
            var events = new EventRecorder(list);

            list[0] = line;

            Assert.Empty(events.All);
            Assert.Same(line, list[0]);
            Assert.Same(list, line.Parent);
            Assert.False(line.IsDeleted);
            Assert.Empty(list.DeletedList);
        }

        [Fact]
        public void Replace_WithNull_Throws_NothingChanged()
        {
            var list = new DomainBindingList<OrderLine>(_context);
            var line = TestData.StoredLine(_context, "a");
            list.Add(line);

            Assert.Throws<ArgumentNullException>(() => list[0] = null);
            Assert.Same(line, list[0]);
            Assert.Empty(list.DeletedList);
        }

        [Fact]
        public void PlainStatefulItems_AddedAndRemoved_KeptAsDeleted_NoParentNorDeletedMark()
        {
            var list = new DomainBindingList<PlainState>(_context);
            var item = new PlainState();
            var events = new EventRecorder(list);
            list.Add(item);

            list.Remove(item);

            Assert.Same(item, Assert.Single(list.DeletedList));
            Assert.True(list.IsDirty);
            Assert.False(item.IsDeleted);
            // no deleted mark for an item that is no domain object: it reports its own state
            Assert.Equal(new[] { "List:ItemAdded:0", "List:ItemDeleted:0" }, events.Of("List"));
        }

        [Fact]
        public void PlainStatefulItems_ReplacedAndCleared()
        {
            var list = new DomainBindingList<PlainState>(_context);
            list.Add(new PlainState());
            list.Add(new PlainState());

            list[0] = new PlainState();
            list.Clear();

            Assert.Empty(list);
            Assert.Equal(3, list.DeletedList.Count);
        }

        /// <summary>
        /// A stateful item that is no domain object: no parent link, no deleted mark, no events.
        /// </summary>
        public sealed class PlainState : ITrackState
        {
            public bool IsValid => true;
            public bool IsSelfValid => true;
            public bool HasWarnings => false;
            public bool HasSelfWarnings => false;
            public bool IsDirty => false;
            public bool IsSelfDirty => false;
            public bool ContainsNewData => false;
            public bool SelfContainsNewData => false;
            public bool IsDeleted => false;
            public bool IsSavable => false;
            public bool IsChild => false;
            public string[] LockedProperties => Array.Empty<string>();
            public bool CanWriteProperty(string propertyName) => true;
            public void CheckRules(bool checkRulesForChildren = true) { }
            public BrokenRulesTreeNode GetBrokenRulesTree(bool useInstanceDescription = false)
                => new BrokenRulesTreeNode("plain", new BrokenRule[0]);
            public IEntityMetadata GetMetadata() => throw new NotSupportedException();
        }
    }
}
