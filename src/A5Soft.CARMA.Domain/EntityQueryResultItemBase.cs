using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Base for query results that are lists of items referencing particular domain entities, e.g. a list of invoices.
    /// Setters must be protected so the ORM can populate them by inheritance and nothing else can.
    /// </summary>
    /// <remarks>A result follows the rules of <see cref="QueryResultBase"/>.</remarks>
    [Serializable]
    public abstract class EntityQueryResultItemBase<T> : QueryResultItemBase
        where T : class
    {
        /// <summary>For the repository's derived class.</summary>
        protected EntityQueryResultItemBase() { }

        /// <summary>For the serialization constructor.</summary>
        protected EntityQueryResultItemBase(DomainEntityIdentity<T> id)
        {
            Id = id;
        }


        /// <summary>
        /// Identity of the entity behind the query result.
        /// Not displayed - it exists to run commands against the underlying entity,
        /// so it carries no Display attribute.
        /// </summary>
        public DomainEntityIdentity<T> Id { get; protected set; }
    }
}
