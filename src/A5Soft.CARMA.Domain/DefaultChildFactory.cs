using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace A5Soft.CARMA.Domain
{
    /// <summary>
    /// a default implementation for <see cref="IChildFactory{TChild}"/> that uses either a constructor taking an
    /// <see cref="IDomainContext"/> (the constructor of a new domain object) or a parameterless constructor; other
    /// parameters must be optional.
    /// </summary>
    /// <typeparam name="TChild">a type of the child items that the factory can create</typeparam>
    public class DefaultChildFactory<TChild> : IChildFactory<TChild>
    {
        // found once per child type: the factory is immutable, so one instance serves every list
        private static readonly Lazy<IChildFactory<TChild>> _shared =
            new Lazy<IChildFactory<TChild>>(NewOrNull);
        private readonly ConstructorInfo _constructor;
        private readonly bool _takesContext;


        /// <summary>
        /// Creates a new instance of child factory.
        /// </summary>
        /// <exception cref="InvalidOperationException">if TChild has neither an IDomainContext nor an empty
        /// constructor</exception>
        public DefaultChildFactory()
        {
            _constructor = GetConstructorInfo(out _takesContext);

            if (null == _constructor) throw new InvalidOperationException(
                $"Type {typeof(TChild).FullName} has neither an IDomainContext nor an empty constructor.");
        }

        private DefaultChildFactory(ConstructorInfo constructor, bool takesContext)
        {
            _constructor = constructor;
            _takesContext = takesContext;
        }


        /// <inheritdoc cref="IChildFactory{TChild}.CreateNew(IDomainObject, IDomainContext)"/>
        /// <exception cref="ArgumentNullException">the constructor takes a context, and none is given</exception>
        /// <remarks>An exception thrown by the child's constructor is rethrown as it is (not wrapped in a
        /// <see cref="TargetInvocationException"/>).</remarks>
        public TChild CreateNew(IDomainObject parent, IDomainContext context)
        {
            if (_takesContext && null == context) throw new ArgumentNullException(nameof(context),
                $"Type {typeof(TChild).FullName} is created with an IDomainContext, and the list has none.");

            // the optional parameters by their defaults
            var parameters = _constructor.GetParameters();
            var arguments = new object[parameters.Length];
            for (var i = 0; i < parameters.Length; i++) arguments[i] = Type.Missing;
            if (_takesContext) arguments[0] = context;

            try
            {
                return (TChild)_constructor.Invoke(BindingFlags.OptionalParamBinding, null, arguments, null);
            }
            catch (TargetInvocationException ex) when (null != ex.InnerException)
            {
                // the constructor's own exception, as if it were called directly
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }


        /// <summary>
        /// Gets the factory of TChild, found once per type and shared (the factory is immutable and thread safe); null if
        /// TChild has neither an IDomainContext nor an empty constructor.
        /// </summary>
        public static IChildFactory<TChild> Shared => _shared.Value;

        /// <summary>
        /// if TChild has either an IDomainContext or an empty constructor returns
        /// a new <see cref="IChildFactory{TChild}"/> instance; otherwise returns null
        /// </summary>
        /// <remarks>Looks up the constructors each time it is called; <see cref="Shared"/> looks them up once.</remarks>
        public static IChildFactory<TChild> NewOrNull()
        {
            var constructor = GetConstructorInfo(out var takesContext);

            if (null == constructor) return null;

            return new DefaultChildFactory<TChild>(constructor, takesContext);
        }


        private static ConstructorInfo GetConstructorInfo(out bool takesContext)
        {
            var all = typeof(TChild).GetConstructors()
                .Select(c => (Constructor: c, Params: c.GetParameters()));

            var constructors = all
                .Where(c =>
                {
                    return c.Params.Length > 0 && c.Params[0].ParameterType == typeof(IDomainContext)
                        && c.Params.Skip(1).All(p => p.IsOptional);
                })
                .ToList();

            if (constructors.Count < 1)
            {
                takesContext = false;
                return all.FirstOrDefault(c => c.Params.All(p => p.IsOptional))
                    .Constructor;
            }

            takesContext = true;

            if (constructors.Count == 1) return constructors[0].Constructor;

            var minParams = constructors.Min(c => c.Params.Length);

            return constructors.First(c => c.Params.Length == minParams).Constructor;
        }
    }
}
