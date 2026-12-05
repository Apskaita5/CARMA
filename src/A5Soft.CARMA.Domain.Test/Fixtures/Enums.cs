using System;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    public enum Status
    {
        Draft = 0,
        Posted = 1,
        Cancelled = 2
    }

    [Flags]
    public enum Options
    {
        None = 0,
        A = 1,
        B = 2,
        C = 4
    }
}
