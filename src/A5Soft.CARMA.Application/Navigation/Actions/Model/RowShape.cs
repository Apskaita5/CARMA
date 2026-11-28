using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// What a row type adds beyond its own entity (<see cref="RowDescription{TRow}"/>).
    /// </summary>
    internal sealed class RowShape
    {
        internal RowShape(Type rowType, Type declaringType)
        {
            RowType = rowType;
            DeclaringType = declaringType;
        }


        internal Type RowType { get; }

        internal Type DeclaringType { get; }

        /// <summary>Entities whose actions the row offers, after its own, with their description.</summary>
        internal List<(Type EntityType, Func<object, IDomainEntityReference> Id, Func<object, string> Description)> Offers { get; }
            = new List<(Type, Func<object, IDomainEntityReference>, Func<object, string>)>();

        /// <summary>Entities whose changes make the row out of date.</summary>
        internal List<(Type EntityType, Func<object, IDomainEntityReference> Id)> Tracks { get; }
            = new List<(Type, Func<object, IDomainEntityReference>)>();

        /// <summary>Makes a new row from the old one and an updated entity, by entity type.</summary>
        internal Dictionary<Type, Func<object, object, object>> From { get; } = new Dictionary<Type, Func<object, object, object>>();
    }
}
