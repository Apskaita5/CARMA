using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using A5Soft.CARMA.Application.DataPortal;

namespace A5Soft.CARMA.Application.Tests.Infrastructure
{
    /// <summary>One call to the fake data portal.</summary>
    public sealed class PortalCall
    {
        public PortalCall(string method, Type useCaseType, object[] args, Type[] genericArgs, CancellationToken token)
        {
            Method = method;
            UseCaseType = useCaseType;
            Args = args;
            GenericArgs = genericArgs;
            Token = token;
        }

        public string Method { get; }
        public Type UseCaseType { get; }
        public object[] Args { get; }
        public Type[] GenericArgs { get; }
        public CancellationToken Token { get; }
    }

    /// <summary>
    /// A client data portal for tests: records the calls and answers each with <see cref="Respond"/> (a result, or an
    /// exception to throw). <see cref="HoldNext"/> keeps the next call waiting until the test completes
    /// <see cref="Held"/>: the way to act (invalidate, change the identity) while a fetch is under way.
    /// </summary>
    public sealed class FakeDataPortal : IClientDataPortal
    {
        public bool IsRemote { get; set; }

        public List<PortalCall> Calls { get; } = new List<PortalCall>();

        public Func<PortalCall, object> Respond { get; set; } = call => null;

        public bool HoldNext { get; set; }

        public TaskCompletionSource<object> Held { get; private set; }

        public Task<TResult> FetchAsync<TResult>(Type useCaseType, CancellationToken cancellationToken = default)
            => RunAsync<TResult>(new PortalCall(nameof(FetchAsync), useCaseType, new object[0], null, cancellationToken));

        public Task<TResult> FetchAsync<TArg, TResult>(Type useCaseType, TArg arg, CancellationToken cancellationToken = default)
            => RunAsync<TResult>(new PortalCall(nameof(FetchAsync), useCaseType, new object[] { arg }, null, cancellationToken));

        public Task<TResult> FetchAsync<TArg, TResult>(Type useCaseType, TArg arg, Type[] genericArgs,
            CancellationToken cancellationToken = default)
            => RunAsync<TResult>(new PortalCall(nameof(FetchAsync), useCaseType, new object[] { arg }, genericArgs, cancellationToken));

        public Task<TResult> FetchAsync<TArg1, TArg2, TResult>(Type useCaseType, TArg1 arg1, TArg2 arg2,
            CancellationToken cancellationToken = default)
            => RunAsync<TResult>(new PortalCall(nameof(FetchAsync), useCaseType, new object[] { arg1, arg2 }, null, cancellationToken));

        public Task<TResult> FetchAsync<TArg1, TArg2, TArg3, TResult>(Type useCaseType, TArg1 arg1, TArg2 arg2,
            TArg3 arg3, CancellationToken cancellationToken = default)
            => RunAsync<TResult>(new PortalCall(nameof(FetchAsync), useCaseType, new object[] { arg1, arg2, arg3 }, null, cancellationToken));

        public Task InvokeAsync(Type useCaseType)
            => RunAsync<object>(new PortalCall(nameof(InvokeAsync), useCaseType, new object[0], null, default));

        public Task InvokeAsync<TArg>(Type useCaseType, TArg arg)
            => RunAsync<object>(new PortalCall(nameof(InvokeAsync), useCaseType, new object[] { arg }, null, default));

        public Task InvokeAsync<TArg1, TArg2>(Type useCaseType, TArg1 arg1, TArg2 arg2)
            => RunAsync<object>(new PortalCall(nameof(InvokeAsync), useCaseType, new object[] { arg1, arg2 }, null, default));

        public Task InvokeAsync<TArg1, TArg2, TArg3>(Type useCaseType, TArg1 arg1, TArg2 arg2, TArg3 arg3)
            => RunAsync<object>(new PortalCall(nameof(InvokeAsync), useCaseType, new object[] { arg1, arg2, arg3 }, null, default));

        private async Task<TResult> RunAsync<TResult>(PortalCall call)
        {
            Calls.Add(call);
            call.Token.ThrowIfCancellationRequested();

            object result;
            if (HoldNext)
            {
                HoldNext = false;
                Held = new TaskCompletionSource<object>();
                result = await Held.Task.ConfigureAwait(false);
            }
            else result = Respond(call);

            if (result is Exception exception) throw exception;
            return (TResult)result;
        }
    }
}
