using System;

namespace A5Soft.CARMA.Domain.Metadata.DataAnnotations
{
    /// <summary>
    /// Declares the kind of a property value and, for fractional numbers, the number of decimal places it is rounded
    /// to. If absent, the metadata infers the kind from the property type (<see cref="DataKindExtensions.InferFrom"/>).
    /// </summary>
    /// <remarks>
    /// <para>A round order is a decision about a concept (amounts, quantities, unit prices, exchange rates) and is
    /// reused in setters, rules and calculations: keep it as an app level constant and use the same constant
    /// everywhere, e.g. <c>[DataKind(DataKind.Amount, RoundOrders.Amount)]</c>,
    /// <c>SetPropertyValue(nameof(Amount), ref _amount, value, RoundOrders.Amount)</c>,
    /// <c>[MinValue(0, RoundOrders.Amount)]</c> and <c>.AccountingRound(RoundOrders.Amount)</c>.</para>
    /// <para>Conventions (checked when the metadata is built and by <see cref="Conventions.DomainConventions"/>): the
    /// kind is compatible with the property type (<see cref="DataKindExtensions.IsCompatibleWith"/>); a round order
    /// only for fractional kinds (<see cref="DataKindExtensions.SupportsRoundOrder"/>), within 0..28 for decimal and
    /// 0..15 for double or float, and equal to the significant digits of the numeric rules on the same property;
    /// <see cref="Lines"/> only for multi line kinds (<see cref="DataKindExtensions.SupportsLines"/>).</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
    public sealed class DataKindAttribute : Attribute
    {
        /// <summary>
        /// Declares the kind of a property value.
        /// </summary>
        /// <param name="kind">the kind of the property value</param>
        public DataKindAttribute(DataKind kind)
        {
            Kind = kind;
        }

        /// <summary>
        /// Declares the kind of a fractional property value and its round order.
        /// </summary>
        /// <param name="kind">the kind of the property value (Decimal, Amount, Percent or Quantity)</param>
        /// <param name="roundOrder">number of decimal places the value is rounded to</param>
        public DataKindAttribute(DataKind kind, int roundOrder) : this(kind)
        {
            RoundOrder = roundOrder;
        }


        /// <summary>
        /// Gets the kind of the property value.
        /// </summary>
        public DataKind Kind { get; }

        /// <summary>
        /// Gets the number of decimal places, if declared.
        /// </summary>
        public int? RoundOrder { get; }

        /// <summary>
        /// Gets or sets the suggested visible line count for <see cref="DataKind.MultilineText"/> and
        /// <see cref="DataKind.Html"/>; 0 (default) for not specified.
        /// </summary>
        public int Lines { get; set; }
    }
}
