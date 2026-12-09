using System;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    [Collection("Culture")]
    public class PropertyMetadataTests
    {
        private static IPropertyMetadata Of(Type type, string property)
            => new DefaultMetadataProvider().GetEntityMetadata(type).GetPropertyMetadata(property);

        [Fact]
        public void Display_TextsResolvedPerCulture()
        {
            var number = Of(typeof(MdInvoice), nameof(MdInvoice.Number));

            using (new CultureScope("en-US"))
            {
                Assert.Equal("Number", number.GetDisplayName());
                Assert.Equal("No.", number.GetDisplayShortName());
                Assert.Equal("The invoice number", number.GetDisplayDescription());
                Assert.Equal("Enter the number", number.GetDisplayPrompt());
            }
            using (new CultureScope("lt-LT"))
            {
                Assert.Equal("Numeris", number.GetDisplayName());
                Assert.Equal("Nr.", number.GetDisplayShortName());
                Assert.Equal("Sąskaitos numeris", number.GetDisplayDescription());
                Assert.Equal("Įveskite numerį", number.GetDisplayPrompt());
            }
            Assert.True(number.IsDisplayDefined);
            Assert.Equal(2, number.GetDisplayOrder());
        }

        [Fact]
        public void NoDisplay_NameSplit_OtherTextsEmpty()
        {
            var customer = Of(typeof(MdInvoice), nameof(MdInvoice.CustomerName));
            var date = Of(typeof(MdInvoice), nameof(MdInvoice.Date));

            Assert.False(customer.IsDisplayDefined);
            Assert.Equal("Customer Name", customer.GetDisplayName());
            Assert.Equal("Customer Name", customer.GetDisplayShortName());
            Assert.Equal(string.Empty, customer.GetDisplayDescription());
            Assert.Equal(string.Empty, customer.GetDisplayPrompt());
            Assert.Equal(string.Empty, customer.GetDisplayEditHint());
            Assert.Equal(DisplayAttribute.DefaultOrder, customer.GetDisplayOrder());
            Assert.Equal("Date", date.GetDisplayShortName());
        }

        [Fact]
        public void Display_OnInterfacePropertyOnly_Used()
        {
            var title = Of(typeof(MdTitledByInterface), nameof(MdTitledByInterface.Title));

            Assert.True(title.IsDisplayDefined);
            Assert.Equal("Title (interface)", title.GetDisplayName());
        }

        [Fact]
        public void Display_OnClassAndInterface_ClassWins()
        {
            Assert.Equal("Title (class)", Of(typeof(MdTitledOwn), nameof(MdTitledOwn.Title)).GetDisplayName());
        }

        [Fact]
        public void GetValue_ReadsThroughTheGetter()
        {
            var instance = new MdValues { Count = 7, Price = 1.5m };

            Assert.Equal(7, Of(typeof(MdValues), nameof(MdValues.Count)).GetValue(instance));
            Assert.Equal(1.5m, Of(typeof(MdValues), nameof(MdValues.Price)).GetValue(instance));
            Assert.Null(Of(typeof(MdValues), nameof(MdValues.Note)).GetValue(instance));
        }

        [Fact]
        public void GetValue_PropertyDeclaredByBaseClass_Read()
        {
            var property = Of(typeof(MdValues), nameof(MdValues.BaseValue));

            Assert.Equal(typeof(MdValueBase), property.DeclaringType);
            Assert.Equal(typeof(MdValues), property.EntityType);
            Assert.Equal("base", property.GetValue(new MdValues()));
        }

        [Fact]
        public void GetValue_InstanceOfAnotherType_ThrowsArgumentException()
        {
            var property = Of(typeof(MdValues), nameof(MdValues.Count));

            var ex = Assert.Throws<ArgumentException>(() => property.GetValue(new MdInvoice()));
            Assert.Throws<ArgumentNullException>(() => property.GetValue(null));

            Assert.Contains($"Instance of type {typeof(MdInvoice).FullName} is not assignable to {typeof(MdValues).FullName}",
                ex.Message);
        }

        [Fact]
        public void IsVisible_FollowsTheConditionProperty()
        {
            var note = Of(typeof(MdValues), nameof(MdValues.Note));
            var instance = new MdValues();

            Assert.Equal(nameof(MdValues.ShowNote), note.VisibilityDependsOn);
            Assert.False(note.IsVisible(instance));
            instance.ShowNote = true;
            Assert.True(note.IsVisible(instance));
            Assert.True(Of(typeof(MdValues), nameof(MdValues.Count)).IsVisible(null));
            Assert.Throws<ArgumentNullException>(() => note.IsVisible(null));
        }

        [Fact]
        public void IsVisible_InversedCondition_Inverted()
        {
            var placeholder = Of(typeof(MdValues), nameof(MdValues.Placeholder));

            Assert.True(placeholder.IsVisible(new MdValues { ShowNote = false }));
            Assert.False(placeholder.IsVisible(new MdValues { ShowNote = true }));
        }

        [Fact]
        public void RoundOrder_DecimalDefaultDeclaredAndInteger()
        {
            Assert.Null(Of(typeof(MdValues), nameof(MdValues.Price)).RoundOrder);
            Assert.Equal(4, Of(typeof(MdValues), nameof(MdValues.Rate)).RoundOrder);
            Assert.Equal(0, Of(typeof(MdValues), nameof(MdValues.Count)).RoundOrder);
            Assert.Equal(14, Of(typeof(MdValues), nameof(MdValues.Price)).GetDisplayWidthHint());
            Assert.Equal(16, Of(typeof(MdValues), nameof(MdValues.Rate)).GetDisplayWidthHint());
        }

        [Fact]
        public void DataKind_DeclaredOrInferred_LinesKept()
        {
            var comment = Of(typeof(MdValues), nameof(MdValues.Comment));

            Assert.Equal(DataKind.MultilineText, comment.DataKind);
            Assert.Equal(5, comment.SuggestedLines);
            Assert.Equal(DataKind.Integer, Of(typeof(MdValues), nameof(MdValues.Count)).DataKind);
            Assert.Equal(DataKind.Enum, Of(typeof(MdValues), nameof(MdValues.Color)).DataKind);
            Assert.Null(Of(typeof(MdValues), nameof(MdValues.Note)).SuggestedLines);
        }

        [Fact]
        public void VisibleWhen_NonBoolCondition_MetadataThrows()
        {
            var ex = Assert.Throws<InvalidOperationException>(
                () => new DefaultMetadataProvider().GetEntityMetadata(typeof(MdBadVisibleWhen)));

            Assert.Contains("Note: [VisibleWhen] names Count, which is not of type bool", ex.Message);
        }

        [Fact]
        public void ListColumn_OperationsAndSummaryRead()
        {
            var amount = Of(typeof(MdReportRow), nameof(MdReportRow.Amount));
            var name = Of(typeof(MdReportRow), nameof(MdReportRow.Name));

            Assert.Equal(ListOperations.Sort | ListOperations.Filter, amount.ListOperations);
            Assert.Equal(SummaryKind.Sum, amount.Summary);
            Assert.Equal(ListOperations.All, name.ListOperations);
            Assert.Equal(SummaryKind.None, name.Summary);
            Assert.Equal(ListOperations.None, Of(typeof(MdValues), nameof(MdValues.Note)).ListOperations);
        }

        [Fact]
        public void ExcludeFromExport_NotExportable()
        {
            Assert.False(Of(typeof(MdValues), nameof(MdValues.Secret)).IsExportable);
            Assert.True(Of(typeof(MdValues), nameof(MdValues.Note)).IsExportable);
        }

        [Fact]
        public void DisplayWidthHint_Enum_LongestLocalizedName()
        {
            var color = Of(typeof(MdValues), nameof(MdValues.Color));

            using (new CultureScope("en-US"))
            {
                Assert.Equal("Green colour".Length, color.GetDisplayWidthHint());
            }
            using (new CultureScope("lt-LT"))
            {
                Assert.Equal("Žalia spalva, labai ilga".Length, color.GetDisplayWidthHint());
            }
            Assert.Same(new DefaultMetadataProvider().GetEnumMetadata<MdColor>(), color.EnumMetadata);
        }

        [Fact]
        public void NullableValueType_UnderlyingKind_NullValueText()
        {
            var amount = Of(typeof(MdValues), nameof(MdValues.Amount));
            var required = Of(typeof(MdValues), nameof(MdValues.Required));

            Assert.Equal(typeof(decimal?), amount.PropertyType);
            Assert.Equal(DataKind.Decimal, amount.DataKind);
            Assert.Equal("(none)", amount.GetDisplayNullValue());
            Assert.Equal(string.Empty, required.GetDisplayNullValue());
            Assert.False(amount.IsReadOnly);
        }
    }
}
