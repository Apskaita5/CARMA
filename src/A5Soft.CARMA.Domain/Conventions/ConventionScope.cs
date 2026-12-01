using System;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// Where a convention rule runs.
    /// </summary>
    /// <remarks>
    /// A rule running at startup checks every plugin before it is accepted, so it must be cheap: reflection only, no
    /// compiling (e.g. of invokers), no serializer contracts, no resources or metadata texts. The app's own assemblies
    /// are never checked at startup: their unit tests do that.
    /// </remarks>
    [Flags]
    public enum ConventionScope
    {
        /// <summary>Unit tests only (<c>CarmaConventions.Validate</c>, <see cref="DomainConventions.Validate(System.Reflection.Assembly, ConventionOptions)"/>).</summary>
        UnitTest = 1,

        /// <summary>At startup only, over every plugin.</summary>
        Startup = 2,

        /// <summary>Both in unit tests and at startup.</summary>
        Both = UnitTest | Startup
    }
}
