using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Conventions.Rules;
using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Checks, by reading IL, that use cases, domain types and repositories read the current time from the app's
    /// clock (<see cref="IClock"/>), never from <see cref="DateTime.Now"/>, <see cref="DateTime.Today"/>,
    /// <see cref="DateTime.UtcNow"/>, <see cref="DateTimeOffset.Now"/> or <see cref="DateTimeOffset.UtcNow"/>
    /// (<see cref="CarmaRules.SystemClock"/>). A warning.
    /// </summary>
    internal sealed class SystemClockRule : ApplicationConventionRule
    {
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public override string Name => CarmaRules.SystemClock;

        public override ConventionSeverity Severity => ConventionSeverity.Warning;

        protected override void Check(ApplicationConventionContext context)
        {
            var framework = new HashSet<Assembly> { typeof(IDomainObject).Assembly, typeof(IUseCase).Assembly };

            foreach (var type in context.Types.Where(t => t.IsClass && !t.Assembly.IsDynamic
                && !framework.Contains(t.Assembly) && IsChecked(t) && !IsNestedInChecked(t)))
            {
                var reported = new HashSet<string>(StringComparer.Ordinal);
                foreach (var (method, property) in FindSystemClockReads(type))
                {
                    var path = GetPath(type, method);
                    if (!reported.Add($"{path}|{property}")) continue;

                    // reported on the method as written, so that [SuppressConvention] on it excuses its lambdas too
                    var member = method.DeclaringType == type ? method
                        : (MemberInfo)type.GetMethods(Declared).FirstOrDefault(m => m.Name == path) ?? method;

                    context.Report(this, type, member, path, $"reads {property} directly: use the app's clock " +
                        $"({nameof(IClock)}: the context's Clock, or take it by constructor), so that tests can fix the " +
                        "time and dates follow the business time zone");
                }
            }
        }


        // a use case, a domain object, a lookup or query result (and its items), a repository
        private static bool IsChecked(Type type)
            => typeof(IUseCase).IsAssignableFrom(type)
                || typeof(IDomainObject).IsAssignableFrom(type)
                || typeof(QueryResultBase).IsAssignableFrom(type)
                || typeof(QueryResultItemBase).IsAssignableFrom(type)
                || type.IsLookup()
                || type.GetInterfaces().Any(i => i.IsDefined(typeof(RepositoryAttribute), false)
                    || i.IsDefined(typeof(UseCaseAttribute), false) || i.IsDefined(typeof(LocalUseCaseAttribute), false));

        // a nested type is read with the type it is nested in (lambdas, async state machines)
        private static bool IsNestedInChecked(Type type)
        {
            for (var outer = type.DeclaringType; null != outer; outer = outer.DeclaringType)
                if (IsChecked(outer)) return true;
            return false;
        }

        private static IEnumerable<(MethodBase Method, string Property)> FindSystemClockReads(Type type)
        {
            foreach (var method in AllMethods(type))
            {
                IReadOnlyList<ILInstruction> instructions;
                try
                {
                    instructions = ILReader.Read(method);
                }
                catch (Exception)
                {
                    continue; // unreadable IL is not judged
                }

                foreach (var instruction in instructions.Where(i => i.IsCall))
                {
                    MethodBase called;
                    try
                    {
                        called = ILReader.ResolveMethod(method, instruction);
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    var property = GetSystemClockProperty(called);
                    if (null != property) yield return (method, property);
                }
            }
        }

        private static string GetSystemClockProperty(MethodBase called)
        {
            if (null == called || !called.IsStatic) return null;

            if (called.DeclaringType == typeof(DateTime))
            {
                switch (called.Name)
                {
                    case "get_Now": return "DateTime.Now";
                    case "get_Today": return "DateTime.Today";
                    case "get_UtcNow": return "DateTime.UtcNow";
                }
            }
            else if (called.DeclaringType == typeof(DateTimeOffset))
            {
                switch (called.Name)
                {
                    case "get_Now": return "DateTimeOffset.Now";
                    case "get_UtcNow": return "DateTimeOffset.UtcNow";
                }
            }

            return null;
        }

        // the method as written: a compiler generated one (a lambda, a local function, a state machine) by the method
        // it was written in, which the compiler puts between angle brackets
        private static string GetPath(Type type, MethodBase method)
        {
            var declaring = method.DeclaringType;
            var written = GetWrittenIn(method.Name);
            if (null != written) return written;
            if (declaring == type || null == declaring) return method.Name;

            return GetWrittenIn(declaring.Name) ?? $"{declaring.Name}.{method.Name}";
        }

        private static string GetWrittenIn(string generatedName)
        {
            var start = generatedName.IndexOf('<');
            var end = generatedName.IndexOf('>');
            return start >= 0 && end > start + 1 ? generatedName.Substring(start + 1, end - start - 1) : null;
        }

        private static IEnumerable<MethodBase> AllMethods(Type type)
        {
            foreach (var method in type.GetMethods(Declared)) yield return method;
            foreach (var constructor in type.GetConstructors(Declared)) yield return constructor;
            foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
                foreach (var method in AllMethods(nested))
                    yield return method;
        }
    }
}
