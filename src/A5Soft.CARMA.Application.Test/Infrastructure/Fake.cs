using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;

namespace A5Soft.CARMA.Application.Tests.Infrastructure
{
    /// <summary>
    /// A do-nothing implementation of any interface (a logger, an event publisher): void methods do nothing, a Task
    /// completes, anything else returns its default, unless a handler for the method's name is set.
    /// </summary>
    public class Fake : DispatchProxy
    {
        private readonly Dictionary<string, Func<object[], object>> _handlers = new Dictionary<string, Func<object[], object>>();

        public static T Of<T>(params (string Method, Func<object[], object> Handler)[] handlers) where T : class
        {
            var proxy = Create<T, Fake>();
            var fake = (Fake)(object)proxy;
            foreach (var (method, handler) in handlers) fake._handlers[method] = handler;
            return proxy;
        }

        protected override object Invoke(MethodInfo targetMethod, object[] args)
        {
            if (_handlers.TryGetValue(targetMethod.Name, out var handler)) return handler(args);

            var type = targetMethod.ReturnType;
            if (type == typeof(void)) return null;
            if (type == typeof(Task)) return Task.CompletedTask;
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}
