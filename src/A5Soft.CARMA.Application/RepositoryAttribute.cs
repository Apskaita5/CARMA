using System;

namespace A5Soft.CARMA.Application
{
    /// <summary>
    /// Marks a repository interface: the persistence boundary of the application, which takes and returns DTOs, plain
    /// objects (POCOs), primitives, lookups and query results only, never domain objects, so that it could be called
    /// across a boundary as a use case is (<see cref="Domain.Conventions.CarmaRules.RepositoryShape"/>).
    /// </summary>
    /// <remarks>
    /// <para>A marker only: the repository is registered as a service by its own
    /// <see cref="Domain.ServiceAttribute"/>, which it must have.</para>
    /// <para>Repository interfaces live in the application (clean architecture): implementations live in the
    /// infrastructure.</para>
    /// <para>Insert, update and identities: a DTO without an identity is an insert, under its preset identity if any
    /// (<see cref="Domain.IDomainEntityDto{T}.PresetId"/>), which must fail if it exists (never an upsert); a DTO with
    /// an identity is an update. The repository returns the DTO stored, with its identity set.</para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Interface, AllowMultiple = false, Inherited = false)]
    public sealed class RepositoryAttribute : Attribute
    {
    }
}
