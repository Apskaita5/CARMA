using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules;
using System;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.RepositoryShape"/>: a repository interface (<see cref="RepositoryAttribute"/>) is a
    /// service (<see cref="ServiceAttribute"/>) of methods only, each returning a task, with a cancellation token only
    /// as its last parameter, no ref or out parameters and no generic methods; its parameters and results hold no
    /// domain object, context, deferred query, expression, delegate, stream or untyped value. In unit tests, they are
    /// walked as serialized (as a use case's, but no domain object is allowed at any depth). A service interface named
    /// <c>…Repository</c> that is not marked is a warning: its shape is not checked.
    /// </summary>
    internal sealed class RepositoryShapeRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.RepositoryShape;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            DataPortalContractResolver resolver = null;

            foreach (var type in context.Types.Where(t => t.IsInterface))
            {
                if (!type.IsDefined(typeof(RepositoryAttribute), false))
                {
                    var name = type.Name.Split('`')[0];
                    if (type.IsDefined(typeof(ServiceAttribute), false)
                        && name.EndsWith("Repository", StringComparison.Ordinal))
                        context.Report(this, type, null, string.Empty, "is a service named as a repository, but is " +
                            "not marked [Repository], so its shape is not checked", ConventionSeverity.Warning);
                    continue;
                }

                if (!type.IsDefined(typeof(ServiceAttribute), false)) context.Report(this, type, string.Empty,
                    "is marked [Repository] but not [Service]: the marker does not register it");

                var interfaces = new[] { type }.Concat(type.GetInterfaces()).ToList();
                foreach (var property in interfaces.SelectMany(i => i.GetProperties())) context.Report(this, type,
                    property, property.Name, "is a property: a repository has methods only");
                foreach (var @event in interfaces.SelectMany(i => i.GetEvents())) context.Report(this, type,
                    @event, @event.Name, "is an event: a repository has methods only");

                foreach (var method in interfaces.SelectMany(i => i.GetMethods()).Where(m => !m.IsSpecialName))
                {
                    if (context.Scope == ConventionScope.UnitTest && null == resolver)
                        resolver = new DataPortalContractResolver();
                    CheckMethod(context, type, method, resolver);
                }
            }
        }

        private void CheckMethod(ApplicationConventionContext context, Type repository, MethodInfo method,
            DataPortalContractResolver resolver)
        {
            void Fail(string path, string message) => context.Report(this, repository, method, path, message);

            if (method.IsGenericMethodDefinition)
                Fail(method.Name, "is generic: a repository's types are declared");

            var walker = null == resolver ? null : new DataPortalWalker(resolver,
                (member, path, message) => context.Report(this, repository, member ?? method, path, message), false);

            var result = method.ReturnType;
            if (!result.IsTask())
            {
                Fail($"{method.Name} result", "is not a Task or a Task<T>: a repository's methods are asynchronous");
            }
            else if (result.IsGenericType)
            {
                var path = $"{method.Name} result";
                var resultType = result.GetGenericArguments()[0];
                var error = FindForbidden(resultType);
                if (null != error) Fail(path, error);
                else walker?.ValidateValue(resultType, path, true, method);
            }

            var parameters = method.GetParameters();
            for (var i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];
                var path = $"{method.Name} parameter {i} ({parameter.Name})";

                if (parameter.ParameterType.IsByRef)
                {
                    Fail(path, "is ref or out: a repository's values are passed by value");
                    continue;
                }

                if (parameter.ParameterType == typeof(CancellationToken))
                {
                    if (i != parameters.Length - 1) Fail(path, "is a cancellation token, which can only be the last " +
                        "parameter");
                    continue;
                }

                var error = FindForbidden(parameter.ParameterType);
                if (null != error) Fail(path, error);
                else walker?.ValidateValue(parameter.ParameterType, path, true, method);
            }
        }

        /// <summary>
        /// Finds what a repository's value cannot be in the type itself, its element type and its type arguments
        /// (nested members are walked in unit tests); null if nothing.
        /// </summary>
        private static string FindForbidden(Type type, int depth = 0)
        {
            if (null == type || depth > 8) return null;
            type = type.UnwrapNullable();

            if (type == typeof(object))
                return "is untyped (object): declare a type";
            if (type.IsDomainObjectLike())
                return $"holds domain object {type}: a repository takes and returns its DTO";
            if (typeof(IDomainContext).IsAssignableFrom(type) || typeof(IValidationEngineProvider).IsAssignableFrom(type)
                || typeof(IMetadataProvider).IsAssignableFrom(type))
                return $"holds {type}, a service of the domain layer: a repository takes data only";
            if (typeof(IQueryable).IsAssignableFrom(type))
                return "is a deferred query (IQueryable): a repository returns materialized data";
            if (typeof(Expression).IsAssignableFrom(type))
                return "is an expression: a repository takes data, not code";
            if (typeof(Delegate).IsAssignableFrom(type))
                return "is a delegate: a repository takes data, not code";
            if (typeof(Stream).IsAssignableFrom(type))
                return $"is a {nameof(Stream)}: use {nameof(Domain.Files.FileContent)} instead";

            if (type.IsArray) return FindForbidden(type.GetElementType(), depth + 1);
            if (type.IsGenericType)
                foreach (var argument in type.GetGenericArguments())
                {
                    var error = FindForbidden(argument, depth + 1);
                    if (null != error) return error;
                }

            return null;
        }
    }
}
