using A5Soft.CARMA.Domain.Rules;
using System;
using System.Linq;
using System.Reflection;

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


        /// <inheritdoc cref="IChildFactory{TChild}.CreateNew(IDomainObject, IValidationEngineProvider)"/>
        public TChild CreateNew(IDomainObject parent, IDomainContext context)
        {
            if (_takesContext && null == context) throw new ArgumentNullException(nameof(context),
                $"Type {typeof(TChild).FullName} is created with an IDomainContext, and the list has none.");

            // the optional parameters by their defaults
            var parameters = _constructor.GetParameters();
            var arguments = new object[parameters.Length];
            for (var i = 0; i < parameters.Length; i++) arguments[i] = Type.Missing;
            if (_takesContext) arguments[0] = context;

            return (TChild)_constructor.Invoke(BindingFlags.OptionalParamBinding, null, arguments, null);
        }


        /// <summary>
        /// if TChild has either an IDomainContext or an empty constructor returns
        /// a new <see cref="IChildFactory{TChild}"/> instance; otherwise returns null
        /// </summary>
        public static IChildFactory<TChild> NewOrNull()
        {
            var constructor = GetConstructorInfo(out var takesContext);

            if (null == constructor) return null;

            return new DefaultChildFactory<TChild>(constructor, takesContext);
        }


        private static ConstructorInfo GetConstructorInfo(out bool takesContext)
        {
            var constructors = typeof(TChild).GetConstructors()
                .Where(c =>
                {
                    var parameters = c.GetParameters();
                    return parameters.Length > 0 && parameters[0].ParameterType == typeof(IDomainContext)
                        && parameters.Skip(1).All(p => p.IsOptional);
                })
                .ToList();

            if (constructors.Count < 1)
            {
                takesContext = false;
                return constructors.FirstOrDefault(c => c.GetParameters().All(p => p.IsOptional));
            }

            takesContext = true;

            if (constructors.Count == 1) return constructors[0];

            var minParams = constructors.Min(c => c.GetParameters().Length);

            return constructors.First(c => c.GetParameters().Length == minParams);
        }
    }
}
