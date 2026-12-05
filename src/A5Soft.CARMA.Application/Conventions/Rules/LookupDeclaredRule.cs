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
    /// Checks, by reading IL, that every lookup a use case fetches is listed in its [UseCase]
    /// (<see cref="CarmaRules.LookupDeclared"/>).
    /// </summary>
    internal sealed class LookupDeclaredRule : ApplicationConventionRule
    {
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        public override string Name => CarmaRules.LookupDeclared;

        protected override void Check(ApplicationConventionContext context)
        {
            var framework = typeof(AuthorizedUseCaseBase<,>).Assembly;

            foreach (var type in context.Types.Where(t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters
                && t.Assembly != framework && null != t.FindGenericBase(typeof(AuthorizedUseCaseBase<,>))))
            {
                // as the lookup service reads it: the first use case interface's attribute
                var attribute = type.GetInterfaces()
                    .Select(i => i.GetCustomAttributes<UseCaseAttribute>().FirstOrDefault())
                    .FirstOrDefault(a => null != a);
                if (null == attribute) continue; // not a use case (reported by the use case rules)

                var declared = attribute.LookupTypes ?? Array.Empty<Type>();
                var fetched = new HashSet<Type>();
                var unknown = false;

                foreach (var lookup in FindFetchedLookups(type, framework))
                {
                    if (null == lookup || lookup.ContainsGenericParameters) unknown = true;
                    else fetched.Add(lookup);
                }

                foreach (var lookup in fetched.Where(l => !declared.Contains(l)))
                    context.Report(this, type, null, string.Empty, $"fetches the lookup {lookup.Name}, but its use case " +
                        "interface does not list it in [UseCase(LookupTypes = ...)]: the lookup service refuses it");

                // a lookup fetched by an app-level base class for a type argument cannot be told: no warning
                if (unknown) continue;

                foreach (var lookup in declared.Where(l => !fetched.Contains(l)))
                    context.Report(this, type, null, string.Empty, $"lists the lookup {lookup.Name} in its [UseCase], " +
                        "but never fetches it (FetchLookupAsync): remove it from the list", ConventionSeverity.Warning);
            }
        }


        // the TLookup of every FetchLookupAsync call in the class, its base classes outside the framework, and the types
        // nested in them (async state machines, lambdas, local functions); null for a call that cannot be resolved
        private static IEnumerable<Type> FindFetchedLookups(Type type, Assembly framework)
        {
            for (var current = type; null != current && current.Assembly != framework; current = current.BaseType)
            {
                foreach (var method in AllMethods(current))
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
                        var called = ILReader.ResolveMethod(method, instruction) as MethodInfo;
                        if (null == called || called.Name != "FetchLookupAsync" || !called.IsGenericMethod) continue;

                        var declaring = called.DeclaringType;
                        if (null == declaring || !declaring.IsGenericType
                            || declaring.GetGenericTypeDefinition() != typeof(AuthorizedUseCaseBase<,>)) continue;

                        yield return called.GetGenericArguments()[0];
                    }
                }
            }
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
