using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application
{
    /// <summary>
    /// The method a use case is invoked through, with a compiled invoker: the remote method
    /// (<see cref="RemoteMethodAttribute"/>), or the method marked <see cref="LocalMethodAttribute"/> of a local use
    /// case. Cached, one per use case interface (and per closed generic method), and shared by everything that invokes
    /// use cases dynamically: the server data portal and the actions.
    /// </summary>
    /// <remarks>
    /// <para>A cancellation token, if the method takes one, is its last parameter; the invoker passes it.</para>
    /// <para>Exceptions thrown by the use case reach the caller as thrown, not wrapped.</para>
    /// </remarks>
    public sealed class UseCaseMethod
    {
        private static readonly ConcurrentDictionary<Type, Lazy<(UseCaseMethod Method, string Error)>> ByUseCase
            = new ConcurrentDictionary<Type, Lazy<(UseCaseMethod, string)>>();
        private static readonly ConcurrentDictionary<MethodInfo, Lazy<UseCaseMethod>> ByMethod
            = new ConcurrentDictionary<MethodInfo, Lazy<UseCaseMethod>>();

        private readonly Func<object, object[], CancellationToken, Task> _invoke;
        private readonly Func<Task, object> _result;


        private UseCaseMethod(MethodInfo method)
        {
            Method = method;
            var parameters = method.GetParameters();
            AcceptsCancellation = parameters.Length > 0
                && parameters[parameters.Length - 1].ParameterType == typeof(CancellationToken);
            ParameterTypes = parameters.Take(parameters.Length - (AcceptsCancellation ? 1 : 0))
                .Select(p => p.ParameterType).ToList();
            if (method.ReturnType.IsGenericType && method.ReturnType.GetGenericTypeDefinition() == typeof(Task<>))
                ResultType = method.ReturnType.GetGenericArguments()[0];

            var useCase = Expression.Parameter(typeof(object), "useCase");
            var arguments = Expression.Parameter(typeof(object[]), "arguments");
            var token = Expression.Parameter(typeof(CancellationToken), "cancellationToken");
            var call = Expression.Call(Expression.Convert(useCase, method.DeclaringType), method, parameters
                .Select((p, i) => AcceptsCancellation && i == parameters.Length - 1 ? (Expression)token
                    : Expression.Convert(Expression.ArrayIndex(arguments, Expression.Constant(i)), p.ParameterType)));
            _invoke = Expression.Lambda<Func<object, object[], CancellationToken, Task>>(
                Expression.Convert(call, typeof(Task)), useCase, arguments, token).Compile();

            if (null != ResultType)
            {
                var task = Expression.Parameter(typeof(Task), "task");
                _result = Expression.Lambda<Func<Task, object>>(Expression.Convert(Expression.Property(
                    Expression.Convert(task, method.ReturnType), nameof(Task<object>.Result)), typeof(object)), task).Compile();
            }
        }


        /// <summary>Gets the method.</summary>
        public MethodInfo Method { get; }

        /// <summary>Gets the types of the method's arguments, the cancellation token excepted.</summary>
        public IReadOnlyList<Type> ParameterTypes { get; }

        /// <summary>Gets whether the method takes a cancellation token, as its last parameter.</summary>
        public bool AcceptsCancellation { get; }

        /// <summary>Gets the type of the method's result; null for a <see cref="Task"/> without one.</summary>
        public Type ResultType { get; }


        /// <summary>
        /// Invokes the method.
        /// </summary>
        /// <param name="useCase">the use case (an implementation of the interface)</param>
        /// <param name="arguments">the arguments, as <see cref="ParameterTypes"/> (no cancellation token); null for none</param>
        /// <param name="cancellationToken">passed to the method if it takes one</param>
        /// <returns>the result; null for none</returns>
        /// <exception cref="ArgumentException">the number of arguments is wrong</exception>
        public async Task<object> InvokeAsync(object useCase, object[] arguments, CancellationToken cancellationToken)
        {
            if (null == useCase) throw new ArgumentNullException(nameof(useCase));
            arguments = arguments ?? Array.Empty<object>();
            if (arguments.Length != ParameterTypes.Count) throw new ArgumentException(
                $"{Method.DeclaringType?.Name}.{Method.Name} takes {ParameterTypes.Count} argument(s), {arguments.Length} given.",
                nameof(arguments));

            var task = _invoke(useCase, AcceptsCancellation ? arguments.Concat(new object[] { null }).ToArray() : arguments,
                cancellationToken) ?? throw new InvalidOperationException(
                $"{Method.DeclaringType?.Name}.{Method.Name} has returned a null task.");
            await task.ConfigureAwait(false);
            return _result?.Invoke(task);
        }


        /// <summary>
        /// Gets the method of a use case interface.
        /// </summary>
        /// <param name="useCaseType">the use case interface</param>
        /// <exception cref="InvalidOperationException">the use case has no method to invoke (the message says why)</exception>
        public static UseCaseMethod Of(Type useCaseType)
        {
            if (TryGet(useCaseType, out var method, out var error)) return method;
            throw new InvalidOperationException($"Use case {useCaseType.FullName} {error}.");
        }

        /// <summary>
        /// Gets the method of a use case interface.
        /// </summary>
        /// <param name="useCaseType">the use case interface</param>
        /// <param name="method">the method; null if none</param>
        /// <param name="error">why there is none; null if there is</param>
        public static bool TryGet(Type useCaseType, out UseCaseMethod method, out string error)
        {
            if (null == useCaseType) throw new ArgumentNullException(nameof(useCaseType));
            (method, error) = ByUseCase.GetOrAdd(useCaseType,
                t => new Lazy<(UseCaseMethod, string)>(() => Find(t), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
            return null != method;
        }

        /// <summary>
        /// Gets the invoker of a closed method, e.g. a generic remote method closed over its arguments.
        /// </summary>
        /// <param name="method">the method: returning a task, closed, with at most a last cancellation token besides
        /// its arguments</param>
        /// <exception cref="ArgumentException">the method cannot be invoked so</exception>
        public static UseCaseMethod For(MethodInfo method)
        {
            if (null == method) throw new ArgumentNullException(nameof(method));
            var error = Check(method);
            if (null != error) throw new ArgumentException($"{method.DeclaringType?.Name}.{method.Name} {error}.", nameof(method));
            return ByMethod.GetOrAdd(method,
                m => new Lazy<UseCaseMethod>(() => new UseCaseMethod(m), LazyThreadSafetyMode.ExecutionAndPublication)).Value;
        }


        /// <summary>
        /// Gets why a use case interface has no method to invoke, without compiling its invoker (cheap, e.g. for checks
        /// at startup); null if it has one.
        /// </summary>
        /// <param name="useCaseType">the use case interface</param>
        internal static string GetDefect(Type useCaseType)
        {
            if (null == useCaseType) throw new ArgumentNullException(nameof(useCaseType));

            var candidate = FindCandidate(useCaseType, out var error);
            if (null == candidate) return error;

            var defect = Check(candidate);
            return null == defect ? null : $"method {candidate.Name} {defect}";
        }

        private static (UseCaseMethod, string) Find(Type useCaseType)
        {
            var candidate = FindCandidate(useCaseType, out var findError);
            if (null == candidate) return (null, findError);

            var error = Check(candidate);
            return null == error ? (For(candidate), (string)null)
                : ((UseCaseMethod)null, $"method {candidate.Name} {error}");
        }

        /// <summary>
        /// Finds the method of a use case interface: its [RemoteMethod], or else its [LocalMethod].
        /// </summary>
        private static MethodInfo FindCandidate(Type useCaseType, out string error)
        {
            error = null;
            if (!useCaseType.IsInterface)
            {
                error = "is not an interface";
                return null;
            }

            var methods = new[] { useCaseType }.Concat(useCaseType.GetInterfaces()).SelectMany(i => i.GetMethods())
                .Where(m => !m.IsSpecialName).Distinct().ToList();
            var remote = methods.Where(m => m.IsDefined(typeof(RemoteMethodAttribute), true)).ToList();
            if (remote.Count > 1)
            {
                error = $"has {remote.Count} methods marked [RemoteMethod]: at most one is allowed";
                return null;
            }

            var candidate = remote.Count == 1 ? remote[0] : null;

            if (null == candidate)
            {
                var local = methods.Where(m => m.IsDefined(typeof(LocalMethodAttribute), true)).ToList();
                if (local.Count > 1)
                {
                    error = $"has {local.Count} methods marked [LocalMethod]: at most one is allowed";
                    return null;
                }
                if (local.Count == 1) candidate = local[0];
            }

            if (null == candidate) error = "has no method marked [RemoteMethod] or [LocalMethod]: exactly one " +
                "is required";
            return candidate;
        }

        private static string Check(MethodInfo method)
        {
            if (method.ReturnType != typeof(Task) && !(method.ReturnType.IsGenericType
                && method.ReturnType.GetGenericTypeDefinition() == typeof(Task<>)))
                return "does not return Task or Task<TResult>";
            if (method.ContainsGenericParameters) return "is generic: close it first";

            var parameters = method.GetParameters();
            if (parameters.Any(p => p.ParameterType.IsByRef)) return "has a ref or out parameter";
            if (parameters.Take(parameters.Length - 1).Any(p => p.ParameterType == typeof(CancellationToken)))
                return "takes a cancellation token that is not its last parameter";
            return null;
        }
    }
}
