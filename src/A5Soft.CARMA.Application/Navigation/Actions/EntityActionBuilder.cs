using A5Soft.CARMA.Application.Navigation.Actions.Model;
using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application.Navigation.Actions
{
    /// <summary>
    /// Declares the actions on an entity (<see cref="EntityActions{TEntity}"/>).
    /// </summary>
    /// <typeparam name="TEntity">the entity type</typeparam>
    public sealed class EntityActionBuilder<TEntity>
        where TEntity : class
    {
        private readonly ActionCollector _collector;


        internal EntityActionBuilder(ActionCollector collector)
        {
            _collector = collector;
        }


        /// <summary>Opens the use case's page or window with the entity as the reference.</summary>
        /// <param name="mode">how the form opens: <see cref="NavigationMode.Edit"/> (the default),
        /// <see cref="NavigationMode.Copy"/> or <see cref="NavigationMode.CreateFor"/>; an entity action always has a
        /// reference, so never <see cref="NavigationMode.New"/></param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public EntityActionOptions<TEntity> Navigate<TUseCase>(NavigationMode mode = NavigationMode.Edit)
            where TUseCase : class
            => Form<TUseCase>(ActionKind.Navigate, mode);

        /// <summary>Opens the use case's dialog with the entity as the reference.</summary>
        /// <param name="mode">how the dialog opens, as for <see cref="Navigate{TUseCase}"/></param>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public EntityActionOptions<TEntity> Dialog<TUseCase>(NavigationMode mode = NavigationMode.Edit)
            where TUseCase : class
            => Form<TUseCase>(ActionKind.Dialog, mode);

        /// <summary>Invokes the use case with the entity's identity.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public EntityActionOptions<TEntity> Execute<TUseCase>() where TUseCase : class
            => Invoke<TUseCase>(ActionKind.Execute);

        /// <summary>Invokes the use case with the entity's identity and gives its file to the GUI.</summary>
        /// <typeparam name="TUseCase">the use case interface</typeparam>
        public EntityActionOptions<TEntity> Download<TUseCase>() where TUseCase : class
            => Invoke<TUseCase>(ActionKind.Download);


        private EntityActionOptions<TEntity> Form<TUseCase>(ActionKind kind, NavigationMode mode)
        {
            var action = _collector.Add(ActionTargetKind.Entity, typeof(TEntity), null, kind, typeof(TUseCase));
            ActionCollector.Require(mode != NavigationMode.New, action,
                "an entity action opens its form with the entity as the reference: New takes none");
            action.Mode = mode;
            return new EntityActionOptions<TEntity>(action);
        }

        private EntityActionOptions<TEntity> Invoke<TUseCase>(ActionKind kind)
        {
            var action = _collector.Add(ActionTargetKind.Entity, typeof(TEntity), null, kind, typeof(TUseCase));
            action.ArgumentType = typeof(DomainEntityIdentity<TEntity>);
            action.Argument = id => id;
            return new EntityActionOptions<TEntity>(action);
        }
    }
}
