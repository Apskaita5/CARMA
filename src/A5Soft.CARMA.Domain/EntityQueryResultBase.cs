using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Base for query results that describes a specific domain entity, e.g. invoice details.
    /// Setters must be protected so the ORM can populate them by inheritance and nothing else can.
    /// </summary>
    /// <remarks>A result follows the rules of <see cref="QueryResultBase"/>.</remarks>
    [Serializable]
    public abstract class EntityQueryResultBase<T> : QueryResultBase
        where T : class
    {
        /// <summary>For the repository's derived class.</summary>
        protected EntityQueryResultBase() { }

        /// <summary>For the serialization constructor.</summary>
        protected EntityQueryResultBase(DomainEntityIdentity<T> id)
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
