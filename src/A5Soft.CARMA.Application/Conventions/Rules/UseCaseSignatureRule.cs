using System;
using System.Reflection;
using System.Threading;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.UseCaseSignature"/>: a remote use case interface is not generic and has exactly one
    /// [RemoteMethod] returning <c>Task</c> or <c>Task&lt;T&gt;</c>, with a cancellation token only as its last
    /// parameter and no ref or out parameter. Reflection only, so also at startup; what the parameters and the result
    /// are made of: <see cref="WireSerializabilityRule"/>. Over one use case
    /// (<see cref="CarmaConventions.Validate(Type, Domain.Conventions.ConventionOptions)"/>), a type that is no remote use
    /// case is reported here too.
    /// </summary>
    internal sealed class UseCaseSignatureRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.UseCaseSignature;

        public override ConventionScope Scope => ConventionScope.Both;

        protected override void Check(ApplicationConventionContext context)
        {
            foreach (var useCase in context.RemoteUseCases) CheckUseCase(context, useCase);
        }

        /// <summary>Checks the signature of a remote use case interface.</summary>
        private void CheckUseCase(ApplicationConventionContext context, Type interfaceType)
        {
            if (interfaceType.ContainsGenericParameters)
            {
                context.Report(this, interfaceType, string.Empty,
                    "a use case interface cannot be generic; a generic remote method can");
                return;
            }

            MethodInfo method;
            try
            {
                method = RemoteUseCaseDescriptor.FindRemoteMethod(interfaceType);
            }
            catch (NotSupportedException ex)
            {
                context.Report(this, interfaceType, string.Empty, ex.Message);
                return;
            }

            var parameters = method.GetParameters();
            for (var i = 0; i < parameters.Length; i++)
            {
                var type = parameters[i].ParameterType;
                var path = $"parameter {i} ({parameters[i].Name})";

                if (type == typeof(CancellationToken))
                {
                    if (i != parameters.Length - 1) context.Report(this, interfaceType, method, path,
                        "a CancellationToken can only be the last parameter");
                }
                else if (type.IsByRef) context.Report(this, interfaceType, method, path,
                    "ref and out parameters cannot cross the data portal");
            }
        }
    }
}
