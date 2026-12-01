using System;
using A5Soft.CARMA.Domain.Files;

namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Inference and compatibility rules for <see cref="DataKind"/>; used by the metadata and by the conventions
    /// (<see cref="Conventions.DomainConventions"/>).
    /// </summary>
    public static class DataKindExtensions
    {
        /// <summary>
        /// Max round order (decimal places) for a decimal value (its max scale).
        /// </summary>
        public const int MaxDecimalRoundOrder = 28;

        /// <summary>
        /// Max round order (decimal places) for a double or float value (the limit of Math.Round).
        /// </summary>
        public const int MaxDoubleRoundOrder = 15;


        /// <summary>
        /// Infers a data kind from a CLR type alone (nullable types are unwrapped).
        /// </summary>
        /// <param name="type">a property (value) type</param>
        public static DataKind InferFrom(Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));
            var t = Nullable.GetUnderlyingType(type) ?? type;

            if (t == typeof(string)) return DataKind.Text;
            if (t == typeof(bool)) return DataKind.Boolean;
            if (t.IsEnum) return DataKind.Enum;
            if (IsIntegral(t)) return DataKind.Integer;
            if (IsFractional(t)) return DataKind.Decimal;
            if (t == typeof(DateTime) || t == typeof(DateTimeOffset)) return DataKind.DateTime;
            if (t == typeof(TimeSpan)) return DataKind.Duration;
            if (typeof(IDomainEntityReference).IsAssignableFrom(t)) return DataKind.Lookup;
            if (typeof(FileContent).IsAssignableFrom(t)) return DataKind.File;
            if (IsDomainBindingList(t)) return DataKind.ChildList;
            if (typeof(IDomainObject).IsAssignableFrom(t)) return DataKind.Child;
            return DataKind.Other;
        }

        /// <summary>
        /// Gets whether the kind can be declared for a property of the type.
        /// </summary>
        /// <param name="kind">a declared data kind</param>
        /// <param name="type">a property (value) type</param>
        public static bool IsCompatibleWith(this DataKind kind, Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));

            var inferred = InferFrom(type);
            if (kind == inferred) return true;

            switch (kind)
            {
                case DataKind.Other:
                    return inferred != DataKind.Child && inferred != DataKind.ChildList;
                case DataKind.Text:
                case DataKind.MultilineText:
                case DataKind.Email:
                case DataKind.Phone:
                case DataKind.Url:
                case DataKind.Password:
                case DataKind.Html:
                case DataKind.Code:
                    return inferred == DataKind.Text;
                case DataKind.File:
                    return inferred == DataKind.Text;   // a file path or name
                case DataKind.Year:
                    return inferred == DataKind.Integer;
                case DataKind.Amount:
                case DataKind.Percent:
                case DataKind.Quantity:
                    return inferred == DataKind.Decimal;
                case DataKind.Date:
                case DataKind.Month:
                    return inferred == DataKind.DateTime;
                case DataKind.Time:
                    return inferred == DataKind.DateTime || inferred == DataKind.Duration;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Gets whether a round order (number of decimal places) may be declared for the kind.
        /// </summary>
        public static bool SupportsRoundOrder(this DataKind kind)
            => kind == DataKind.Decimal || kind == DataKind.Amount
                || kind == DataKind.Percent || kind == DataKind.Quantity;

        /// <summary>
        /// Gets whether a suggested line count may be declared for the kind.
        /// </summary>
        public static bool SupportsLines(this DataKind kind)
            => kind == DataKind.MultilineText || kind == DataKind.Html;

        /// <summary>
        /// Gets the max round order for a fractional type: <see cref="MaxDecimalRoundOrder"/> for decimal,
        /// <see cref="MaxDoubleRoundOrder"/> otherwise.
        /// </summary>
        /// <param name="type">a property (value) type</param>
        public static int GetMaxRoundOrder(Type type)
        {
            if (null == type) throw new ArgumentNullException(nameof(type));
            var t = Nullable.GetUnderlyingType(type) ?? type;
            return t == typeof(decimal) ? MaxDecimalRoundOrder : MaxDoubleRoundOrder;
        }

        /// <summary>
        /// Gets whether the kind is numeric.
        /// </summary>
        public static bool IsNumeric(this DataKind kind)
            => kind == DataKind.Integer || kind == DataKind.Year || kind.SupportsRoundOrder();

        /// <summary>
        /// Gets whether the kind is a date or a time.
        /// </summary>
        public static bool IsTemporal(this DataKind kind)
            => kind == DataKind.DateTime || kind == DataKind.Date || kind == DataKind.Month
                || kind == DataKind.Time || kind == DataKind.Duration;

        /// <summary>
        /// Gets the list operations that make sense for the kind.
        /// </summary>
        /// <remarks>Search: text like kinds, lookups and enums (their displayed text). Sort and filter: anything but
        /// files, children, passwords and HTML. Group: as sort, but not multi line text either.</remarks>
        public static ListOperations GetApplicableListOperations(this DataKind kind)
        {
            switch (kind)
            {
                case DataKind.File:
                case DataKind.Child:
                case DataKind.ChildList:
                case DataKind.Password:
                case DataKind.Html:
                    return ListOperations.None;
                case DataKind.Text:
                case DataKind.Email:
                case DataKind.Phone:
                case DataKind.Url:
                case DataKind.Code:
                case DataKind.Lookup:
                case DataKind.Enum:
                    return ListOperations.All;
                case DataKind.MultilineText:
                    return ListOperations.Sort | ListOperations.Search | ListOperations.Filter;
                default:
                    return ListOperations.Sort | ListOperations.Filter | ListOperations.Group;
            }
        }

        /// <summary>
        /// Gets whether the summary makes sense for the kind.
        /// </summary>
        /// <remarks>Sum: integers, decimals, amounts and quantities. Average: numeric kinds but years. Min and max:
        /// numeric and temporal kinds. Count: any kind.</remarks>
        public static bool SupportsSummary(this DataKind kind, SummaryKind summary)
        {
            switch (summary)
            {
                case SummaryKind.None:
                case SummaryKind.Count:
                    return true;
                case SummaryKind.Sum:
                    return kind == DataKind.Integer || kind == DataKind.Decimal
                        || kind == DataKind.Amount || kind == DataKind.Quantity;
                case SummaryKind.Average:
                    return kind.IsNumeric() && kind != DataKind.Year;
                case SummaryKind.Min:
                case SummaryKind.Max:
                    return kind.IsNumeric() || kind.IsTemporal();
                default:
                    return false;
            }
        }


        internal static bool IsIntegral(Type t)
            => t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte)
                || t == typeof(uint) || t == typeof(ulong) || t == typeof(ushort) || t == typeof(sbyte);

        internal static bool IsFractional(Type t)
            => t == typeof(decimal) || t == typeof(double) || t == typeof(float);

        internal static bool IsDomainBindingList(Type t)
        {
            for (var current = t; null != current && current != typeof(object); current = current.BaseType)
            {
                if (current.IsGenericType && current.GetGenericTypeDefinition() == typeof(DomainBindingList<>))
                    return true;
            }
            return false;
        }
    }
}
