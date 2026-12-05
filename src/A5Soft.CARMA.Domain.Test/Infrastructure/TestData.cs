using A5Soft.CARMA.Domain.Tests.Fixtures;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// Builders of the objects the cases share.
    /// </summary>
    public static class TestData
    {
        /// <summary>
        /// A stored line: not new, clean, valid, without warnings.
        /// </summary>
        public static OrderLine StoredLine(IDomainContext context, string id, string name = "line", int qty = 1,
            string note = "note")
            => new OrderLine.Dto { Id = id, Name = name, Qty = qty, Note = note }.ToEntity(context);

        /// <summary>
        /// A new line, valid and without warnings once its rules are checked.
        /// </summary>
        public static OrderLine NewLine(IDomainContext context, string name = "line", int qty = 1, string note = "note")
            => new OrderLine(context) { Name = name, Qty = qty, Note = note };

        /// <summary>
        /// A stored, clean order with the stored lines given.
        /// </summary>
        public static Order StoredOrder(IDomainContext context, string id = "o1", params string[] lineIds)
        {
            var dto = new Order.Dto { Id = id, Name = "order" };
            foreach (var lineId in lineIds)
                dto.Lines.Add(new OrderLine.Dto { Id = lineId, Name = "line " + lineId, Qty = 1, Note = "note" });
            return dto.ToEntity(context);
        }
    }
}
