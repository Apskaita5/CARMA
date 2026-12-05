using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Base for query results that are lists of items, e.g. a report with multiple rows.
    /// Setters must be protected so the ORM can populate them by inheritance and nothing else can.
    /// </summary>
    /// <remarks>A row follows the rules of <see cref="QueryResultBase"/>.</remarks>
    [Serializable]
    public abstract class QueryResultItemBase : QueryResultBase
    {
        /// <summary>For the repository's derived class.</summary>
        protected QueryResultItemBase() { }


        /// <summary>
        /// Gets whether the row matches a search string (client side search): the implementation decides what is
        /// searched and how, usually <c>searchString.IsFoundInAny(Name, Code)</c>
        /// (<see cref="Extensions.IsFoundInAny"/>, where an empty search matches everything).
        /// Never throws: an empty or white space search matches everything, a null value matches nothing.
        /// </summary>
        /// <param name="searchString">the string to search for</param>
        /// <returns>true if the row matches</returns>
        public abstract bool Match(string searchString);
    }
}
