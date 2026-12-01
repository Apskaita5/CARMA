using System;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Application.Authorization;
using A5Soft.CARMA.Application.DataPortal;
using A5Soft.CARMA.Application.Retry;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// <see cref="CarmaRules.ExceptionFactory"/>: the app's exception factory, probed with made-up arguments: every member
    /// returns an exception with a non-empty message, and <see cref="IExceptionFactory.ServiceUnavailable"/> keeps the
    /// thrown exception as its inner exception (without it, retries and the transient stop of repeated actions break).
    /// Over an instance only (<see cref="ApplicationConventionContext.ExceptionFactory"/>): a run by reflection only
    /// checks nothing.
    /// </summary>
    internal sealed class ExceptionFactoryRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.ExceptionFactory;

        protected override void Check(ApplicationConventionContext context)
        {
            var factory = context.ExceptionFactory;
            if (null == factory) return;

            var type = factory.GetType();
            var map = type.GetInterfaceMap(typeof(IExceptionFactory));

            void Fail(string member, string message)
            {
                var index = Array.FindIndex(map.InterfaceMethods, m => m.Name == member);
                context.Report(this, type, index < 0 ? null : map.TargetMethods[index], member, message);
            }

            Exception Probe(string member, Func<Exception> create)
            {
                Exception result;
                try
                {
                    result = create();
                }
                catch (Exception ex)
                {
                    Fail(member, $"throws {ex.GetType().Name}: {ex.Message}");
                    return null;
                }

                if (null == result) Fail(member, "returns no exception");
                else if (string.IsNullOrWhiteSpace(result.Message)) Fail(member, "returns an exception without a message");
                return result;
            }

            Probe(nameof(IExceptionFactory.NotAuthorized),
                () => factory.NotAuthorized(Array.Empty<Permission>(), "probe"));
            Probe(nameof(IExceptionFactory.AdminOnly), () => factory.AdminOnly("probe"));
            Probe(nameof(IExceptionFactory.VersionMismatch), () => factory.VersionMismatch(new VersionMismatchData
            {
                ClientAppName = "probe", ClientAppVersion = new Version(1, 0), ServerAppName = "probe",
                ServerAppVersion = new Version(2, 0), Reason = "probe"
            }, new InvalidOperationException("probe")));
            Probe(nameof(IExceptionFactory.InternalError),
                () => factory.InternalError(new InvalidOperationException("probe"), "probe-correlation-id"));

            var transient = new TransientException("probe service", TimeSpan.FromMinutes(5), "probe");
            var thrown = new InvalidOperationException("probe", transient);
            var unavailable = Probe(nameof(IExceptionFactory.ServiceUnavailable),
                () => factory.ServiceUnavailable(transient, thrown));
            if (null != unavailable && unavailable.ToTransientException() != transient)
                Fail(nameof(IExceptionFactory.ServiceUnavailable),
                    "drops the thrown exception: pass it as the inner exception, so that the transient one is still found");
        }
    }
}
