using System;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// Marks a field of a domain object that holds no stored state, e.g. a cache of a calculated value (rebuilt from
    /// the stored fields) or a transient UI state: its DTO need not carry it.
    /// </summary>
    /// <remarks>Every other instance field of a domain object is taken for stored state, which its DTO carries: the
    /// convention rule <see cref="Conventions.CarmaRules.DtoRoundTrip"/> checks that it survives the round trip domain
    /// object → DTO → domain object, and reports a field that does not, unless it is marked.</remarks>
    [AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
    public sealed class NotStoredAttribute : Attribute
    {
    }
}
