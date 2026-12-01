using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.LocalMethodInvoker"/>: the [LocalMethod] of a local use case compiles into its invoker
    /// (<see cref="UseCaseMethod"/>). Unit tests only, as it compiles; a defect of the method's shape is reported by
    /// <see cref="LocalMethodShapeRule"/> instead.
    /// </summary>
    internal sealed class LocalMethodInvokerRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.LocalMethodInvoker;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var useCase in context.UseCaseInterfaces)
            {
                if (!useCase.IsDefined(typeof(LocalUseCaseAttribute), false)) continue;

                var localMethods = LocalMethodShapeRule.GetLocalMethods(useCase);
                if (localMethods.Count != 1 || null != UseCaseMethod.GetDefect(useCase)) continue;

                try
                {
                    if (!UseCaseMethod.TryGet(useCase, out _, out var error))
                        context.Report(this, useCase, localMethods[0], localMethods[0].Name, error);
                }
                catch (System.Exception ex)
                {
                    context.Report(this, useCase, localMethods[0], localMethods[0].Name,
                        $"cannot be compiled into an invoker: {ex.Message}");
                }
            }
        }
    }
}
