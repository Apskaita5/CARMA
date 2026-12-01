using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Authorization;
using A5Soft.CARMA.Application.DataPortal;
using A5Soft.CARMA.Application.Retry;
using A5Soft.CARMA.Domain;
using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application
{
    /// <summary>
    /// Creates the app's localized exceptions the framework throws: authorization failures, a service that is
    /// temporarily unavailable, a client that does not match the server, and the text for an internal error.
    /// Implemented by the app, because the messages are localized; called in the current UI culture (on the server,
    /// the caller's).
    /// </summary>
    /// <remarks>Every member returns an exception with a non-empty message; <see cref="ServiceUnavailable"/> keeps the
    /// thrown exception as its inner exception. A unit test checks an implementation with
    /// <c>Conventions.CarmaConventions.ValidateExceptionFactory</c>.</remarks>
    [Service(ServiceLifetime.Singleton)]
    public interface IExceptionFactory
    {
        /// <summary>
        /// Gets the exception for an identity that holds none of the permissions a use case requires.
        /// </summary>
        /// <param name="permissions">the permissions, any of which would do</param>
        /// <param name="context">additional context, if any</param>
        /// <returns>an app defined, localized exception</returns>
        NotAuthorizedException NotAuthorized(IReadOnlyCollection<Permission> permissions, string context = null);

        /// <summary>
        /// Gets the exception for an identity that is not an administrator, invoking a use case meant for
        /// administrators only.
        /// </summary>
        /// <param name="context">additional context, if any</param>
        /// <returns>an app defined, localized exception</returns>
        NotAuthorizedException AdminOnly(string context = null);

        /// <summary>
        /// Gets the business exception that a transient failure becomes at the use case boundary, e.g. "The mail
        /// service is temporarily unavailable, please try again in 5 minutes".
        /// </summary>
        /// <param name="transient">the transient failure: its <see cref="TransientException.ServiceName"/> and
        /// <see cref="TransientException.RetryAfter"/> make the message. A
        /// <see cref="DataPortalUnavailableException"/> is the application server, which only the app can name.</param>
        /// <param name="thrown">the exception thrown, which holds the transient one: pass it as the inner exception,
        /// so that retry logic still finds the transient one</param>
        /// <returns>a business exception, e.g. the app's ServiceUnavailableException</returns>
        BusinessException ServiceUnavailable(TransientException transient, Exception thrown);

        /// <summary>
        /// Client side: gets the business exception for a client that does not match the server, stating what the
        /// user should do (e.g. "A new version is available: restart the application").
        /// </summary>
        /// <param name="data">the details of the mismatch</param>
        /// <param name="innerException">the cause, for the log; pass it as the inner exception</param>
        BusinessException VersionMismatch(VersionMismatchData data, Exception innerException);

        /// <summary>
        /// Gets the business exception whose message tells the user about an internal error (a bug), e.g. "Internal
        /// error, please contact the administrator (correlation id {0})". Shown by the GUI for a failed action
        /// (<see cref="Navigation.Actions.ActionFailure.InternalError"/>), prefixed with the item's description when an
        /// action runs once per selected row.
        /// </summary>
        /// <param name="exception">the error, logged already; pass it as the inner exception</param>
        /// <param name="correlationId">the id the error is logged under, for the user to quote</param>
        BusinessException InternalError(Exception exception, string correlationId);
    }
}
