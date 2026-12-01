using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.LocalMethodShape"/>: [LocalMethod] (the method actions invoke) only on a local use case, at
    /// most one, returning a task with at most a last cancellation token besides its arguments; checked for every use
    /// case interface declared, implemented here or not. Nothing is compiled, so it also runs at startup
    /// (<see cref="LocalMethodInvokerRule"/> compiles).
    /// </summary>
    internal sealed class LocalMethodShapeRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.LocalMethodShape;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var useCase in context.UseCaseInterfaces)
            {
                var localMethods = GetLocalMethods(useCase);
                if (localMethods.Count < 1) continue;

                if (!useCase.IsDefined(typeof(LocalUseCaseAttribute), false))
                    context.Report(this, useCase, localMethods[0], localMethods[0].Name, "is marked [LocalMethod], but " +
                        "the use case is not a local one: a remote use case invokes its [RemoteMethod]");
                else if (localMethods.Count > 1)
                    context.Report(this, useCase, string.Empty,
                        $"has {localMethods.Count} methods marked [LocalMethod]: at most one is allowed");
                else
                {
                    var defect = UseCaseMethod.GetDefect(useCase);
                    if (null != defect) context.Report(this, useCase, localMethods[0], localMethods[0].Name, defect);
                }
            }
        }

        /// <summary>The methods of a use case interface (and its base interfaces) marked [LocalMethod].</summary>
        internal static List<MethodInfo> GetLocalMethods(Type useCase)
            => new[] { useCase }.Concat(useCase.GetInterfaces()).SelectMany(i => i.GetMethods())
                .Where(m => m.IsDefined(typeof(LocalMethodAttribute), false)).Distinct().ToList();
    }
}
