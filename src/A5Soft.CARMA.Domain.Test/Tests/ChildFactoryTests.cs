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
