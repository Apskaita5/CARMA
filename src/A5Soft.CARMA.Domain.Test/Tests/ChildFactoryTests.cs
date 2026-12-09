using System;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class ChildFactoryTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void NewOrNull_ContextConstructor_Selected()
        {
            var line = DefaultChildFactory<OrderLine>.NewOrNull().CreateNew(null, _context);

            Assert.NotNull(line);
            Assert.True(line.IsNew);
        }

        [Fact]
        public void NewOrNull_OptionalParameters_FilledWithDefaults()
        {
            var created = DefaultChildFactory<OptionalCtor>.NewOrNull().CreateNew(null, _context);

            Assert.Equal("x", created.Note);
        }

        [Fact]
        public void NewOrNull_SeveralContextConstructors_FewestParameters()
        {
            var created = DefaultChildFactory<MultiCtor>.NewOrNull().CreateNew(null, _context);

            Assert.Equal("one", created.UsedConstructor);
        }

        [Fact]
        public void NewOrNull_ParameterlessOnly_Selected()
        {
            var created = DefaultChildFactory<ParameterlessOnly>.NewOrNull().CreateNew(null, null);

            Assert.NotNull(created);
        }

        [Fact]
        public void NewOrNull_NoUsableConstructor_Null_ConstructorThrows()
        {
            Assert.Null(DefaultChildFactory<NoUsableConstructor>.NewOrNull());
            Assert.Throws<InvalidOperationException>(() => new DefaultChildFactory<NoUsableConstructor>());
        }

        // B107: the constructors are looked up once per child type, not for every list
        [Fact]
        public void Shared_OneInstancePerType_EveryListGetsIt()
        {
            var first = new DomainBindingList<OrderLine>(_context);
            var second = new DomainBindingList<OrderLine>(_context);

            Assert.NotNull(DefaultChildFactory<OrderLine>.Shared);
            Assert.Same(DefaultChildFactory<OrderLine>.Shared, DefaultChildFactory<OrderLine>.Shared);
            Assert.Same(DefaultChildFactory<OrderLine>.Shared, first.ChildFactory);
            Assert.Same(first.ChildFactory, second.ChildFactory);
            Assert.NotSame(DefaultChildFactory<OrderLine>.NewOrNull(), DefaultChildFactory<OrderLine>.NewOrNull());
        }

        [Fact]
        public void Shared_NoUsableConstructor_Null()
        {
            Assert.Null(DefaultChildFactory<NoUsableConstructor>.Shared);
        }

        [Fact]
        public void Shared_ConcurrentFirstUse_OneInstance()
        {
            var factories = new IChildFactory<MultiCtor>[16];

            System.Threading.Tasks.Parallel.For(0, factories.Length,
                i => factories[i] = DefaultChildFactory<MultiCtor>.Shared);

            Assert.All(factories, f => Assert.Same(factories[0], f));
        }

        [Fact]
        public void CreateNew_ContextRequiredButNull_Throws()
        {
            var factory = DefaultChildFactory<OrderLine>.NewOrNull();

            Assert.Throws<ArgumentNullException>(() => factory.CreateNew(null, null));
        }

        [Fact]
        public void CreateNew_ConstructorThrows_OriginalException()
        {
            var factory = DefaultChildFactory<Thrower>.NewOrNull();

            var ex = Assert.Throws<FormatException>(() => factory.CreateNew(null, _context));

            Assert.Equal("boom", ex.Message);
        }

        [Fact]
        public void List_DefaultChildFactory_AssignedOrNull()
        {
            var lines = new DomainBindingList<OrderLine>(_context);
            var unusable = new DomainBindingList<NoUsableConstructor>(_context);

            Assert.IsType<DefaultChildFactory<OrderLine>>(lines.ChildFactory);
            Assert.Null(unusable.ChildFactory);
        }
    }
}
