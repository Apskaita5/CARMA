using System;

namespace A5Soft.CARMA.Application
{
    /// <summary>
    /// Used to designate a service (use case or other) interface method that should be invoked locally.
    /// There could only be one (main) local method per local service interface.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
    public sealed class LocalMethodAttribute : Attribute
    {
    }
}
