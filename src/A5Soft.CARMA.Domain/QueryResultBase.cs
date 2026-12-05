using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Base for query results. Setters must be protected so the ORM can populate them by inheritance and nothing else
    /// can.
    /// </summary>
    /// <remarks>
    /// <para>A query result may hold values derived from any tables, even when it describes one entity (e.g. an
    /// IsUsed flag joining other entities' tables).</para>
    /// <para>Properties with protected setters are filled from the database; every other value is calculated. A
    /// stored calculated value (in a private setter or a field) is filled by the repository, e.g. through
    /// <see cref="CalculateSubtotals"/>, and travels by wire as it is; a getter without a backing value computes on
    /// the spot.</para>
    /// <para>The repository fills a result through a derived class of its own, which sets the protected setters and
    /// adds no public members; a local deployment returns that instance as it is. So a result is not sealed and has
    /// a protected parameterless constructor, and no public constructor: nothing else builds one from raw
    /// values. A result never derives from another concrete result (only the repository's derived class does): a
    /// variant shares an abstract base with it.</para>
    /// <para>Query results cross the repository boundary, which may be on another server, so every concrete result
    /// needs the private all-properties serialization constructor (see <see cref="SerializationConstructorAttribute"/>),
    /// with a parameter for each stored value, calculated ones included: a value it leaves out is refused by the data
    /// portal (see <see cref="Conventions.CarmaRules.ReadOnlyShape"/>).</para>
    /// </remarks>
    [Serializable]
    public abstract class QueryResultBase
    {
        /// <summary>For the repository's derived class.</summary>
        protected QueryResultBase() { }


        /// <summary>
        /// Fills the stored calculated values from the result's own values: the repository's hook, called after it
        /// has set the values from the database. Virtual and declared here so a repository holding only the base
        /// (looping over the rows it has just materialized) can call it. A result without calculated values does
        /// nothing.
        /// </summary>
        /// <remarks>Idempotent: calling it again gives the same values. It is not called after deserialization: the
        /// values travel by wire.</remarks>
        public virtual void CalculateSubtotals() { }
    }
}
