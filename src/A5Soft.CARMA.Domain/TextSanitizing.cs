namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// How a text is sanitized (<see cref="TextSanitizer"/>), e.g. by a string property setter
    /// (<c>SetPropertyValue(ref _name, value, TextSanitizing.SingleLine)</c>).
    /// </summary>
    /// <remarks>Sanitizing cleans what no user means to type: control characters, invisible formatting characters
    /// (which let a text look like another one), odd spaces and line breaks; it composes the text (Unicode NFC), so
    /// that equal texts compare equal. It never escapes anything (HTML, SQL: that is the job of the output and of
    /// parameters) nor changes case, and it is no validation: a rule still checks the value.</remarks>
    public enum TextSanitizing
    {
        /// <summary>
        /// Not sanitized: the text as given.
        /// </summary>
        None = 0,

        /// <summary>
        /// A single line of text (a name, a code, an address line, an email): control characters and invisible
        /// formatting characters removed, line breaks, tabs and odd spaces (e.g. non-breaking ones) made spaces, runs
        /// of spaces made one, trimmed, composed (NFC).
        /// </summary>
        SingleLine = 1,

        /// <summary>
        /// Several lines of text (a comment, a description, a postal address): control characters (but tabs) and
        /// invisible formatting characters removed, line breaks made <see cref="TextSanitizer.LineBreak"/>, odd spaces
        /// made spaces, each line's trailing spaces and the text's leading and trailing blank lines and spaces removed,
        /// composed (NFC). Spaces within a line are kept (e.g. an indentation).
        /// </summary>
        MultiLine = 2
    }
}
