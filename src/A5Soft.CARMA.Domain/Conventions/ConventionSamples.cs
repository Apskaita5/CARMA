using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Domain.Conventions
{
    /// <summary>
    /// Sample factories for the convention rules that work on instances (<see cref="CarmaRules.DtoRoundTrip"/>): they
    /// create the samples of the types a rule cannot create itself, e.g. a domain object whose constructor takes a
    /// service, or a value type that validates its arguments.
    /// </summary>
    /// <remarks>A factory is used before the rule's own ways of creating a sample. A sample is a valid instance with
    /// non-default data (what the rule compares); a domain object's stored fields are filled by the rule
    /// afterwards.</remarks>
    public sealed class ConventionSamples
    {
        private readonly Dictionary<Type, Func<IDomainContext, object>> _factories =
            new Dictionary<Type, Func<IDomainContext, object>>();


        /// <summary>
        /// Adds (or replaces) the sample factory of a type.
        /// </summary>
        /// <typeparam name="T">the type of the samples</typeparam>
        /// <param name="factory">a method creating a new sample</param>
        /// <returns>these samples, for chaining</returns>
        public ConventionSamples For<T>(Func<T> factory)
        {
            if (null == factory) throw new ArgumentNullException(nameof(factory));
            _factories[typeof(T)] = c => factory();
            return this;
        }

        /// <summary>
        /// Adds (or replaces) the sample factory of a type created in a domain context, e.g. a domain object.
        /// </summary>
        /// <typeparam name="T">the type of the samples</typeparam>
        /// <param name="factory">a method creating a new sample in the domain context given</param>
        /// <returns>these samples, for chaining</returns>
        public ConventionSamples For<T>(Func<IDomainContext, T> factory)
        {
            if (null == factory) throw new ArgumentNullException(nameof(factory));
            _factories[typeof(T)] = c => factory(c);
            return this;
        }

        /// <summary>
        /// Gets whether a sample factory is set for a type.
        /// </summary>
        /// <param name="type">the type</param>
        public bool Has(Type type) => null != type && _factories.ContainsKey(type);

        /// <summary>
        /// Creates a sample of a type by its factory, if one is set.
        /// </summary>
        /// <param name="type">the type of the sample</param>
        /// <param name="context">the domain context the sample is created in</param>
        /// <param name="sample">the sample created; null if no factory is set</param>
        /// <returns>true if a factory is set (and has created the sample), otherwise false</returns>
        /// <exception cref="InvalidOperationException">the factory returned null, or a value of another type</exception>
        public bool TryCreate(Type type, IDomainContext context, out object sample)
        {
            sample = null;
            if (null == type || !_factories.TryGetValue(type, out var factory)) return false;

            sample = factory(context);
            if (null == sample || !type.IsInstanceOfType(sample)) throw new InvalidOperationException(
                $"The sample factory of {type.FullName} returned {(null == sample ? "null" : sample.GetType().FullName)}.");
            return true;
        }
    }
}
