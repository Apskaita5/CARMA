using System;
using System.Linq;
using System.Text.Json;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class DtoTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void DomainEntityDto_FromOld_SetsId_NotPresetId()
        {
            var dto = TestData.StoredOrder(_context, "o1").ToDto();

            Assert.Equal("o1", dto.Id.Key);
            Assert.Null(dto.PresetId);
        }

        [Fact]
        public void DomainEntityDto_FromNewWithPreset_SetsPresetId_NotId()
        {
            var order = new Order(_context);
            order.Preset("p1");

            var dto = order.ToDto();

            Assert.Null(dto.Id);
            Assert.Equal("p1", dto.PresetId.Key);
        }

        [Fact]
        public void DomainObjectDto_IsDirty_IsSelfDirtyOnly()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");
            order.Lines[0].Name = "changed";

            var dto = order.ToDto();

            Assert.True(order.IsDirty);
            Assert.False(dto.IsDirty);
            Assert.True(dto.Lines[0].IsDirty);
        }

        [Fact]
        public void EntityDtoConstructor_IdAndPresetId_Throws()
        {
            var dto = new Order.Dto { Id = "a", PresetId = "b" };

            Assert.Throws<ArgumentException>(() => dto.ToEntity(_context));
        }

        [Fact]
        public void EntityDtoConstructor_Id_OldClean_OrDirtyWhenFlagged()
        {
            var clean = new Order.Dto { Id = "o1" }.ToEntity(_context);
            var dirty = new Order.Dto { Id = "o2", IsDirty = true }.ToEntity(_context);

            Assert.False(clean.IsNew);
            Assert.False(clean.IsSelfDirty);
            Assert.False(dirty.IsNew);
            Assert.True(dirty.IsSelfDirty);
            Assert.True(dirty.SelfContainsNewData);
        }

        [Fact]
        public void EntityDtoConstructor_NoId_New_Dirty_NoNewData()
        {
            var order = new Order.Dto().ToEntity(_context);

            Assert.True(order.IsNew);
            Assert.True(order.IsSelfDirty);
            Assert.False(order.SelfContainsNewData);
        }

        [Fact]
        public void EntityDtoConstructor_PresetId_NewWithId()
        {
            var order = new Order.Dto { PresetId = "P1" }.ToEntity(_context);

            Assert.True(order.IsNew);
            Assert.Equal("p1", order.Id.Key);
        }

        [Fact]
        public void EntityDtoConstructor_PresetIdNotAllowed_Throws()
        {
            var dto = new Address.Dto { PresetId = "x" };

            Assert.Throws<InvalidOperationException>(() => dto.ToEntity(_context));
        }

        [Fact]
        public void ObjectDtoConstructor_CleanUnlessFlagged()
        {
            var clean = new Settings.Dto { Title = "t" }.ToEntity(_context);
            var dirty = new Settings.Dto { Title = "t", IsDirty = true }.ToEntity(_context);

            Assert.False(clean.IsDirty);
            Assert.Equal("t", clean.Title);
            Assert.True(dirty.IsDirty);
        }

        [Fact]
        public void RoundTrip_ToDtoToEntity_SameState()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1", "l2");
            order.Name = "renamed";
            order.Amount = 12.5m;
            order.Rate = 0.25;
            order.Date = new DateTime(2026, 3, 4);
            order.Due = new DateTime(2026, 4, 5);
            order.Stamp = new DateTime(2026, 3, 4, 10, 11, 12);
            order.Status = Status.Posted;
            order.Filter = Status.Cancelled;
            order.Options = Options.A | Options.B;
            order.OptionsOrNull = Options.C;
            order.Address = new Address(_context) { Street = "Main" };
            order.Address.Kid.Name = "kid";

            var back = order.ToDto().ToEntity(_context);

            Assert.Equal(order.Id, back.Id);
            Assert.Equal("renamed", back.Name);
            Assert.Equal(12.5m, back.Amount);
            Assert.Equal(0.25, back.Rate);
            Assert.Equal(order.Date, back.Date);
            Assert.Equal(order.Due, back.Due);
            Assert.Equal(order.Stamp, back.Stamp);
            Assert.Equal(Status.Posted, back.Status);
            Assert.Equal(Status.Cancelled, back.Filter);
            Assert.Equal(Options.A | Options.B, back.Options);
            Assert.Equal(Options.C, back.OptionsOrNull);
            Assert.Equal(new[] { "l1", "l2" }, back.Lines.Select(l => l.Id.Key).ToArray());
            Assert.Equal("Main", back.Address.Street);
            Assert.Equal("kid", back.Address.Kid.Name);
            Assert.Equal(2, back.Total);
            Assert.True(back.IsSelfDirty);
        }

        [Fact]
        public void RoundTrip_DeletedChildren_Restored()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1", "l2");
            order.Lines.Remove(order.Lines.Single(l => l.Id.Key == "l1"));

            var back = order.ToDto().ToEntity(_context);

            Assert.Equal("l2", Assert.Single(back.Lines).Id.Key);
            var deleted = Assert.Single(back.Lines.DeletedList);
            Assert.Equal("l1", deleted.Id.Key);
            Assert.True(deleted.IsDeleted);
            Assert.True(back.IsDirty);
        }

        [Fact]
        public void DtoConstructor_RegisterCurrentChildValues_HooksChildren()
        {
            var order = TestData.StoredOrder(_context, "o1", "l1");

            order.Lines[0].Name = "changed";

            Assert.Equal(1, order.ChildChangedCount);
            Assert.Same(order, order.Lines.Parent);
            Assert.Same(order.Lines, order.Lines[0].Parent);
        }

        [Fact]
        public void Dtos_AreSerializable_DomainObjectsAreNot()
        {
            Assert.True(typeof(DomainObjectDto<>).IsSerializable);
            Assert.True(typeof(DomainEntityDto<>).IsSerializable);
            Assert.False(typeof(DomainObject<>).IsSerializable);
            Assert.False(typeof(DomainEntity<>).IsSerializable);
            Assert.False(typeof(DomainBindingList<>).IsSerializable);
        }

        [Fact]
        public void Dto_JsonRoundTrip_KeepsIdentities()
        {
            var dto = TestData.StoredOrder(_context, "o1", "l1").ToDto();

            var back = JsonSerializer.Deserialize<Order.Dto>(JsonSerializer.Serialize(dto));

            Assert.Equal(dto.Id, back.Id);
            Assert.Null(back.PresetId);
            Assert.Equal("l1", Assert.Single(back.Lines).Id.Key);
        }
    }
}
