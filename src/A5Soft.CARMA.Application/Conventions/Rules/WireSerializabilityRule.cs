using System;
using System.Reflection;
using System.Threading;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.WireSerializability"/>: every parameter and the result of a remote method can cross the data
    /// portal, at any depth, as it will actually be serialized (<see cref="DataPortalWalker"/>). Unit tests only: it
    /// builds Json contracts, which is costly. A use case whose signature is invalid is left to
    /// <see cref="UseCaseSignatureRule"/>.
    /// </summary>
    internal sealed class WireSerializabilityRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.WireSerializability;

        protected override void Check(ApplicationConventionContext context)
        {
            var resolver = new DataPortalContractResolver();
            foreach (var useCase in context.RemoteUseCases) CheckUseCase(context, useCase, resolver);
        }

        /// <summary>Walks the parameters and the result of a remote use case.</summary>
        private void CheckUseCase(ApplicationConventionContext context, Type interfaceType,
            DataPortalContractResolver resolver)
        {
            if (interfaceType.ContainsGenericParameters) return;

            MethodInfo method;
            try
            {
                method = RemoteUseCaseDescriptor.FindRemoteMethod(interfaceType);
            }
            catch (NotSupportedException)
            {
                return;
            }

            var walker = new DataPortalWalker(resolver,
                (member, path, message) => context.Report(this, interfaceType, member, path, message));

            var parameters = method.GetParameters();
            for (var i = 0; i < parameters.Length; i++)
            {
                var type = parameters[i].ParameterType;
                if (type == typeof(CancellationToken) || type.IsByRef || type.ContainsGenericParameters) continue;
                walker.ValidateValue(type, $"parameter {i} ({parameters[i].Name})", true, method);
            }

            if (method.ReturnType.IsGenericType)
            {
                var resultType = method.ReturnType.GetGenericArguments()[0];
                if (!resultType.ContainsGenericParameters) walker.ValidateValue(resultType, "result", true, method);
            }
        }
    }
}
