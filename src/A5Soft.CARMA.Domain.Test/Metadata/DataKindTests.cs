using System;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Metadata
{
    public class DataKindTests
    {
        [Theory]
        [InlineData(typeof(string), DataKind.Text)]
        [InlineData(typeof(int), DataKind.Integer)]
        [InlineData(typeof(long?), DataKind.Integer)]
        [InlineData(typeof(decimal), DataKind.Decimal)]
        [InlineData(typeof(double), DataKind.Decimal)]
        [InlineData(typeof(bool), DataKind.Boolean)]
        [InlineData(typeof(DateTime), DataKind.DateTime)]
        [InlineData(typeof(TimeSpan), DataKind.Duration)]
        [InlineData(typeof(MdColor?), DataKind.Enum)]
        [InlineData(typeof(CustomerLookup), DataKind.Lookup)]
        [InlineData(typeof(DomainBindingList<OrderLine>), DataKind.ChildList)]
        [InlineData(typeof(FileContent), DataKind.File)]
        [InlineData(typeof(OrderLine), DataKind.Child)]
        [InlineData(typeof(Guid), DataKind.Other)]
        public void InferFrom_ClrType_Kind(Type type, DataKind expected)
        {
            Assert.Equal(expected, DataKindExtensions.InferFrom(type));
        }

        [Theory]
        [InlineData(DataKind.Email, typeof(string), true)]
        [InlineData(DataKind.Email, typeof(int), false)]
        [InlineData(DataKind.File, typeof(string), true)]
        [InlineData(DataKind.Year, typeof(int), true)]
        [InlineData(DataKind.Amount, typeof(decimal?), true)]
        [InlineData(DataKind.Amount, typeof(int), false)]
        [InlineData(DataKind.Date, typeof(DateTimeOffset), true)]
        [InlineData(DataKind.Time, typeof(TimeSpan), true)]
        [InlineData(DataKind.Other, typeof(Guid), true)]
        [InlineData(DataKind.Other, typeof(OrderLine), false)]
        [InlineData(DataKind.Lookup, typeof(string), false)]
        public void IsCompatibleWith_DocumentedTable(DataKind kind, Type type, bool expected)
        {
            Assert.Equal(expected, kind.IsCompatibleWith(type));
        }
    }
}
