using System;
using System.Collections.Generic;
using A5Soft.CARMA.Application.DataPortal.Protocol;

namespace A5Soft.CARMA.Application.IoC
{
    /// <summary>
    /// The remote services and trusted wire types of the scans merged so far, by wire name.
    /// </summary>
    internal sealed class WireNames
    {
        public Dictionary<string, Type> UseCases { get; } = new Dictionary<string, Type>(StringComparer.Ordinal);
        public Dictionary<string, Type> TrustedWireTypes { get; } = new Dictionary<string, Type>(StringComparer.Ordinal);

        public void Merge(AssemblyScan scan, Action<string, Type, Type> onClash)
        {
            RemoteUseCaseRegistry.Merge(UseCases, scan.RemoteServices, (existing, type) => onClash("use cases", existing, type));
            RemoteUseCaseRegistry.Merge(TrustedWireTypes, scan.TrustedWireTypes, (existing, type) => onClash("types", existing, type));
        }
    }
}
