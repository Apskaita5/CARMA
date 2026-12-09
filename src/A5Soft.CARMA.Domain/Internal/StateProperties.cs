using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace A5Soft.CARMA.Domain.Internal
{
    /// <summary>
    /// The state properties a domain object announces in WPF binding mode (<see cref="ITrackState.IsDirty"/>,
    /// <see cref="ITrackState.IsValid"/>, <see cref="ITrackState.IsSavable"/>, <see cref="ITrackState.HasWarnings"/>):
    /// for its bindings only. A parent does not take them for a change of its child: the change that caused them has
    /// reached it already, and it announces its own state.
    /// </summary>
    internal static class StateProperties
    {
        private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(ITrackState.IsDirty), nameof(ITrackState.IsValid), nameof(ITrackState.IsSavable),
            nameof(ITrackState.HasWarnings)
        };

        /// <summary>
        /// Gets whether a property change of a child is a state announcement: a state property of a stateful child.
        /// </summary>
        public static bool IsAnnouncement(object child, PropertyChangedEventArgs e)
            => child is ITrackState && null != e && null != e.PropertyName && Names.Contains(e.PropertyName);
    }
}
