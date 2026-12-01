namespace A5Soft.CARMA.Domain.Metadata
{
    /// <summary>
    /// Kind of a property value: a hint for editors, alignment, width and formatting. Not for persistence: values
    /// may be added or reordered.
    /// </summary>
    /// <remarks>
    /// <para>Declared by <see cref="DataAnnotations.DataKindAttribute"/>; if not declared, inferred from the property
    /// type (<see cref="DataKindExtensions.InferFrom"/>): string → <see cref="Text"/>, bool → <see cref="Boolean"/>,
    /// enum → <see cref="Enum"/>, integral → <see cref="Integer"/>, fractional → <see cref="Decimal"/>,
    /// DateTime(Offset) → <see cref="DateTime"/>, TimeSpan → <see cref="Duration"/>, lookup → <see cref="Lookup"/>,
    /// FileContent → <see cref="File"/>, DomainBindingList → <see cref="ChildList"/>, other domain object →
    /// <see cref="Child"/>; anything else → <see cref="Other"/>.</para>
    /// <para>Conventions (checked by <see cref="Conventions.DomainConventions"/>): a declared kind must be compatible
    /// with the property type (<see cref="DataKindExtensions.IsCompatibleWith"/>).</para>
    /// </remarks>
    public enum DataKind
    {
        /// <summary>Anything not covered by the other kinds.</summary>
        Other = 0,

        /// <summary>Single line text (string).</summary>
        Text,
        /// <summary>Multi line text (string).</summary>
        MultilineText,
        /// <summary>An email address (string).</summary>
        Email,
        /// <summary>A phone number (string).</summary>
        Phone,
        /// <summary>An URL (string).</summary>
        Url,
        /// <summary>A password or other secret typed in (string); masked when edited.</summary>
        Password,
        /// <summary>Formatted (HTML) text (string).</summary>
        Html,
        /// <summary>An identifier, e.g. VAT code, IBAN, document series (string): monospace, often upper case,
        /// no spell checking.</summary>
        Code,

        /// <summary>An integral number.</summary>
        Integer,
        /// <summary>A year (integral number): shown without group separators.</summary>
        Year,
        /// <summary>A fractional number (decimal, double or float).</summary>
        Decimal,
        /// <summary>A money amount (fractional number): always shown with its fixed decimal places.</summary>
        Amount,
        /// <summary>A percentage (fractional number); how a stored value maps to the percents shown
        /// (e.g. 0.15 → 15 %) is an app-wide convention.</summary>
        Percent,
        /// <summary>A quantity (fractional number): trailing zeros are dropped for display.</summary>
        Quantity,

        /// <summary>A date and time (DateTime or DateTimeOffset).</summary>
        DateTime,
        /// <summary>A date only (DateTime or DateTimeOffset).</summary>
        Date,
        /// <summary>A month, i.e. year and month only (DateTime or DateTimeOffset); normalizing it to the first day
        /// of the month is a domain rule.</summary>
        Month,
        /// <summary>A time of day (DateTime, DateTimeOffset or TimeSpan).</summary>
        Time,
        /// <summary>A duration (TimeSpan).</summary>
        Duration,

        /// <summary>A boolean value.</summary>
        Boolean,
        /// <summary>An enum value (incl. flags; see <see cref="IEnumMetadata.IsFlags"/>).</summary>
        Enum,
        /// <summary>A lookup, i.e. a reference to an entity (<see cref="IDomainEntityReference"/>).</summary>
        Lookup,
        /// <summary>A file (<see cref="Files.FileContent"/>) or a file path or name (string).</summary>
        File,
        /// <summary>A child domain object.</summary>
        Child,
        /// <summary>A list of child domain objects (<see cref="DomainBindingList{TChild}"/>).</summary>
        ChildList
    }
}
