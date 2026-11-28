using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Describes a row type (<see cref="RowDescription{TRow}"/>).
    /// </summary>
    /// <typeparam name="TRow">the row type</typeparam>
    public sealed class RowBuilder<TRow>
        where TRow : class
    {
        private readonly RowShape _shape;


        internal RowBuilder(RowShape shape)
        {
            _shape = shape;
        }


        /// <summary>
        /// The row offers the actions of an entity it refers to, as a group of its context menu after its own actions.
        /// The row also tracks the entity (<see cref="Tracks{TEntity}"/>).
        /// </summary>
        /// <param name="id">gets the entity's identity from the row; null when the row refers to none</param>
        /// <param name="description">gets the entity's short localized description from the row (e.g. the customer's
        /// name), for <c>{0}</c> in the offered actions' texts; the row's own <c>ToString()</c> describes another
        /// entity</param>
        /// <typeparam name="TEntity">the entity type</typeparam>
        public RowBuilder<TRow> Offers<TEntity>(Func<TRow, DomainEntityIdentity<TEntity>> id, Func<TRow, string> description)
            where TEntity : class
        {
            if (null == id) throw new ArgumentNullException(nameof(id));
            if (null == description) throw new ArgumentNullException(nameof(description));
            Require(!_shape.Offers.Exists(o => o.EntityType == typeof(TEntity)), $"offers {typeof(TEntity).Name} twice");
            _shape.Offers.Add((typeof(TEntity), r => id((TRow)r), r => description((TRow)r)));
            if (!_shape.Tracks.Exists(t => t.EntityType == typeof(TEntity))) _shape.Tracks.Add((typeof(TEntity), r => id((TRow)r)));
            return this;
        }

        /// <summary>
        /// A change of an entity the row refers to (<see cref="IChangeHub"/>) concerns the row: it is replaced (the
        /// action's replacement, or <see cref="From{TEntity}"/>) or refreshed.
        /// </summary>
        /// <param name="id">gets the entity's identity from the row; null when the row refers to none</param>
        /// <typeparam name="TEntity">the entity type</typeparam>
        public RowBuilder<TRow> Tracks<TEntity>(Func<TRow, DomainEntityIdentity<TEntity>> id) where TEntity : class
        {
            if (null == id) throw new ArgumentNullException(nameof(id));
            Require(!_shape.Tracks.Exists(o => o.EntityType == typeof(TEntity)),
                $"tracks {typeof(TEntity).Name} twice (Offers tracks it too)");
            _shape.Tracks.Add((typeof(TEntity), r => id((TRow)r)));
            return this;
        }

        /// <summary>
        /// Remakes the row from an updated entity, without fetching: when a change carries the updated entity
        /// (<see cref="EntityChange.Entity"/>, e.g. published by the entity's form after saving), the row is replaced by
        /// the new one. For the row's own entity, or an entity it offers or tracks.
        /// </summary>
        /// <param name="convert">makes the new row from the old one (which keeps what the entity does not hold, e.g.
        /// joined names) and the entity; copies values, never keeps the entity; returns null when it cannot, and the
        /// row is refreshed</param>
        /// <typeparam name="TEntity">the entity type</typeparam>
        public RowBuilder<TRow> From<TEntity>(Func<TRow, TEntity, TRow> convert) where TEntity : class
        {
            if (null == convert) throw new ArgumentNullException(nameof(convert));
            Require(!_shape.From.ContainsKey(typeof(TEntity)), $"is made from {typeof(TEntity).Name} twice");
            _shape.From.Add(typeof(TEntity), (r, e) => e is TEntity entity ? convert((TRow)r, entity) : null);
            return this;
        }


        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException($"{typeof(TRow).Name} {message}");
        }
    }
}
