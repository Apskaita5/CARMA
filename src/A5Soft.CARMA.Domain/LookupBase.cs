using System;
using System.Runtime.CompilerServices;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// A base class for lookups (implements equality overloads).
    /// </summary>
    /// <remarks>
    /// <para>A lookup holds only its referenced entity's own data, which usually means its own table (on rare
    /// occasions more tables, but only those that belong to the entity): never a fact joined from other entities'
    /// tables (e.g. IsUsed, which a domain entity or a query result may hold). It has no calculated properties: every
    /// property has a protected setter, filled from the database; helper methods (and non-public helper properties)
    /// are fine. A lookup may be of a child entity (e.g. the tax rates of the settings); it may hold the lookups of its
    /// entity's child entities, but refers to any other entity by its identity.</para>
    /// <para>A lookup list is the same for every use case that requests it: the client keeps one list per lookup type
    /// for the scope, whichever use case fetched it. A list that depends on the requester is another lookup type; one
    /// that depends on the identity or the tenant is filtered by the lookup service's DoFetchAsync (the cache is
    /// cleared when the identity changes).</para>
    /// <para>The repository fills a lookup through a derived class of its own, which sets the protected setters and
    /// adds no public members; a local deployment returns that instance as it is. So a lookup is not sealed and has
    /// a protected parameterless constructor, and no public constructor: nothing else builds one from raw values. It
    /// crosses the data portal through its private serialization constructor
    /// (<see cref="SerializationConstructorAttribute"/>), with a parameter for each property.</para>
    /// <para>A lookup never derives from another concrete lookup (only the repository's derived class does): a variant
    /// shares an abstract base with it.</para>
    /// <para>Lookups compare by the identity of the entity referenced: two lookups of different types referencing
    /// the same entity are equal (and collide in a HashSet).</para>
    /// <para>The LookupBase implementation is fully compatible with HashSet and Dictionary out of the box.</para>
    /// </remarks>
    public abstract class LookupBase<T> : ILookup<T>, IEquatable<LookupBase<T>>
    {
        /// <summary>For the repository's derived class.</summary>
        protected LookupBase() { }


        /// <summary>
        /// An id (primary key) of the referenced entity: set by the repository's derived class, and by the
        /// serialization constructor.
        /// </summary>
        public DomainEntityIdentity<T> Id { get; protected set; }


        #region Equality Operations

        /// <summary>
        /// Overloads the equality operator for two instances of LookupBase.
        /// </summary>
        /// <param name="first">The first instance of LookupBase.</param>
        /// <param name="second">The second instance of LookupBase.</param>
        /// <returns>
        /// Returns true if both instances are the same or both are null, otherwise false.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(LookupBase<T> first, LookupBase<T> second)
        {
            // Use ReferenceEquals for null checks - faster than 'is null'
            if (ReferenceEquals(first, null)) return ReferenceEquals(second, null);
            return first.Equals(second);
        }

        /// <summary>
        /// Determines whether two LookUp instances are not equal.
        /// </summary>
        /// <param name="first">The first instance of LookUp.</param>
        /// <param name="second">The second instance of LookUp.</param>
        /// <returns>
        /// Returns true if they are not equal, otherwise false.
        /// </returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(LookupBase<T> first, LookupBase<T> second)
        {
            return !(first == second);
        }

        /// <summary>
        /// Converts the <see cref="LookupBase{T}"/> object to <see cref="DomainEntityIdentity{T}"/>.
        /// Automatically retrieves the <see cref="LookupBase{T}.Id"/> property if the <paramref name="lookup"/> is not null.
        /// </summary>
        /// <param name="lookup">The <see cref="LookupBase{T}"/> object to be converted.</param>
        public static implicit operator DomainEntityIdentity<T>(LookupBase<T> lookup)
        {
            return lookup?.Id;
        }

        #endregion

        #region IDomainEntityReference Implementation

        /// <inheritdoc cref="IDomainEntityReference.DomainEntityType"/>
        Type IDomainEntityReference.DomainEntityType => typeof(T);

        /// <inheritdoc cref="IDomainEntityReference.DomainEntityType"/>
        string IDomainEntityReference.DomainEntityKey => Id?.Key ?? string.Empty;

        #endregion

        #region ISearchable Implementation

        /// <summary>
        /// Gets whether the lookup matches a search string (client side search): the implementation decides what is
        /// searched and how, usually <c>searchString.IsFoundInAny(Name, Code)</c>
        /// (<see cref="Extensions.IsFoundInAny"/>, where an empty search matches everything).
        /// Never throws: an empty or white space search matches everything, a null value matches nothing.
        /// </summary>
        /// <param name="searchString">a search string to compare to</param>
        /// <returns>a value indicating whether the lookup matches the search string</returns>
        public abstract bool Match(string searchString);

        #endregion

        #region Equality Overrides

        /// <summary>
        /// Determines whether the specified object is equal to the current lookup.
        /// Optimized to leverage DomainEntityIdentity's cached hash code.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool Equals(object obj)
        {
            // Fast path: check exact type match first
            if (obj is LookupBase<T> lookup)
                return Equals(lookup);

            return false;
        }

        /// <summary>
        /// Determines whether the specified lookup is equal to the current lookup.
        /// Type-safe equality without boxing.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(LookupBase<T> other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (ReferenceEquals(this, other)) return true;

            if (ReferenceEquals(Id, null)) return ReferenceEquals(other.Id, null);

            // Delegate to DomainEntityIdentity's optimized equality
            // This uses cached hash code for fast rejection
            return Id == other.Id;
        }

        /// <summary>
        /// Returns the hash code for this lookup.
        /// Leverages DomainEntityIdentity's pre-computed hash code for maximum performance.
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override int GetHashCode()
        {
            // Use DomainEntityIdentity's cached hash code directly
            // No string allocation or computation needed
            return Id?.GetHashCode() ?? 0;
        }

        #endregion
    }
}
