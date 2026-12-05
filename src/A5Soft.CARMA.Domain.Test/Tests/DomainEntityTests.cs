using System;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class DomainEntityTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        [Fact]
        public void New_IsNew_IdNull()
        {
            var product = new Product(_context);

            Assert.True(product.IsNew);
            Assert.Null(product.Id);
        }

        [Fact]
        public void IdentityConstructor_MarksOld_Clean()
        {
            var product = new Product(new DomainEntityIdentity<Product>("p1"), _context);

            Assert.False(product.IsNew);
            Assert.Equal(new DomainEntityIdentity<Product>("p1"), product.Id);
            Assert.False(product.IsDirty);
        }

        [Fact]
        public void IdentityConstructor_NullIdentity_ThrowsUnlessNewAllowed()
        {
            Assert.Throws<InvalidOperationException>(() => new Product(null, _context));

            var product = new Product(null, _context, allowNewIdentity: true);

            Assert.True(product.IsNew);
        }

        [Fact]
        public void MarkOld_SetsIdAndClean_NullThrows()
        {
            var product = new Product(_context) { Name = "a" };

            product.Old("p1");

            Assert.False(product.IsNew);
            Assert.Equal("p1", product.Id.Key);
            Assert.False(product.IsDirty);
            Assert.Throws<ArgumentException>(() => product.OldIdentity(null));
        }

        [Fact]
        public void MarkNew_ClearsId_IsNew_Dirty()
        {
            var product = new Product(new DomainEntityIdentity<Product>("p1"), _context);

            product.New();

            Assert.True(product.IsNew);
            Assert.Null(product.Id);
            Assert.True(product.IsDirty);
        }

        [Fact]
        public void SetId_Allowed_PresetsOnNew_RaisesIdChanged()
        {
            var order = new Order(_context) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(order);

            order.Preset("O-1");

            Assert.True(order.IsNew);
            Assert.Equal("o-1", order.Id.Key);
            Assert.Equal(new[] { "Changed:Id" }, events.All);
        }

        [Fact]
        public void SetId_NotAllowed_Throws()
        {
            var product = new Product(_context);

            Assert.Throws<InvalidOperationException>(() => product.Preset("p1"));
        }

        [Fact]
        public void SetId_Existing_Throws()
        {
            var order = TestData.StoredOrder(_context);

            Assert.Throws<InvalidOperationException>(() => order.Preset("other"));
        }

        [Fact]
        public void SetId_SameId_NoChange()
        {
            var order = new Order(_context);
            order.Preset("o1");
            order.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(order);

            order.Preset("O1");

            Assert.Empty(events.All);
        }

        [Fact]
        public void SetId_Null_Throws()
        {
            var product = new Product(_context);

            Assert.Throws<ArgumentNullException>(() => product.PresetIdentity(null));
        }

        [Fact]
        public void IsSavable_NewDeleted_False()
        {
            var product = new Product(_context) { Name = "a" };

            product.Del();

            Assert.False(product.IsSavable);
        }

        [Fact]
        public void IsSavable_OldDeleted_TrueEvenWhenInvalid()
        {
            var product = new Product(new DomainEntityIdentity<Product>("p1"), _context);
            product.CheckRules();
            Assert.False(product.IsValid);

            product.Del();

            Assert.True(product.IsSavable);
        }

        [Fact]
        public void IsSavable_DirtyValidTrue_InvalidFalse()
        {
            var product = new Product(new DomainEntityIdentity<Product>("p1"), _context);

            product.Name = "a";
            var valid = product.IsSavable;
            product.Name = "";

            Assert.True(valid);
            Assert.False(product.IsSavable);
        }

        [Fact]
        public void CopyConstructor_IsNew_NoId_RulesNotCopied()
        {
            var source = new Product(new DomainEntityIdentity<Product>("p1"), _context);
            source.CheckRules();
            Assert.False(source.IsValid);

            var copy = new Product(source);
            var validBeforeCheck = copy.IsValid;
            copy.CheckRules();

            Assert.True(copy.IsNew);
            Assert.Null(copy.Id);
            Assert.True(validBeforeCheck);
            Assert.False(copy.IsValid);
        }

        [Fact]
        public void GetBrokenRulesTree_Description_NewOldOrInstance()
        {
            var newProduct = new Product(_context);
            var oldProduct = new Product(new DomainEntityIdentity<Product>("p1"), _context);
            var metadata = newProduct.GetMetadata();

            Assert.Equal(metadata.GetDisplayNameForNew(), newProduct.GetBrokenRulesTree().EntityDisplayName);
            Assert.Equal(metadata.GetDisplayNameForOld(), oldProduct.GetBrokenRulesTree().EntityDisplayName);
            Assert.Equal("Product p1", oldProduct.GetBrokenRulesTree(true).EntityDisplayName);
        }

        [Fact]
        public void Metadata_HasId_NotIsNew()
        {
            var metadata = new Product(_context).GetMetadata();

            Assert.Contains(nameof(Product.Id), metadata.PropertyNames);
            Assert.DoesNotContain(nameof(Product.IsNew), metadata.PropertyNames);
        }
    }
}
