using A5Soft.CARMA.Domain;
using System;

namespace A5Soft.CARMA.Application
{
    /// <summary>
    /// Interface for a logger to use for the application.
    /// </summary>
    /// <remarks>
    /// <para>Every app registers an implementation (a demo app may register one that logs nothing): the startup fails
    /// without one. Logging is critical unless the app explicitly decides otherwise.</para>
    /// <para>Each method has an overload taking the session the event belongs to
    /// (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>), which the implementation logs as a property
    /// of its own (e.g. Serilog's <c>ForContext("SessionId", sessionId)</c>), so that a session's entries can be
    /// filtered. The session's user is in the session's login entry, so the user is not logged with each entry.</para>
    /// <para>Scoped and transient services, use cases among them, log through
    /// <see cref="Authorization.Identity.IAuthenticationStateProvider.Logger"/> (or
    /// <see cref="IApplicationContext.Logger"/>), which adds the scope's session on its own; a singleton logs with
    /// the session id of the call it serves, if any.</para>
    /// </remarks>
    [Service(ServiceLifetime.Singleton)]
    public interface ILogger
    {

        /// <summary>
        /// Logs a critical application exception.
        /// </summary>
        /// <param name="exception">an exception that caused the critical failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogCritical(Exception exception, params object[] args);

        /// <summary>
        /// Logs a critical application exception.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="exception">an exception that caused the critical failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogCritical(Guid sessionId, Exception exception, params object[] args);

        /// <summary>
        /// Logs a critical application exception.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="exception">an exception that caused the critical failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogCritical(string message, Exception exception, params object[] args);

        /// <summary>
        /// Logs a critical application exception.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="exception">an exception that caused the critical failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogCritical(Guid sessionId, string message, Exception exception, params object[] args);

        /// <summary>
        /// Logs a critical application exception.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogCritical(string message, params object[] args);

        /// <summary>
        /// Logs a critical application exception.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogCritical(Guid sessionId, string message, params object[] args);

        /// <summary>
        /// Logs an application exception that is not critical.
        /// </summary>
        /// <param name="exception">an exception that caused the failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogError(Exception exception, params object[] args);

        /// <summary>
        /// Logs an application exception that is not critical.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="exception">an exception that caused the failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogError(Guid sessionId, Exception exception, params object[] args);

        /// <summary>
        /// Logs an application exception that is not critical.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="exception">an exception that caused the failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogError(string message, Exception exception, params object[] args);

        /// <summary>
        /// Logs an application exception that is not critical.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="exception">an exception that caused the failure</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogError(Guid sessionId, string message, Exception exception, params object[] args);

        /// <summary>
        /// Logs an application exception that is not critical.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogError(string message, params object[] args);

        /// <summary>
        /// Logs an application exception that is not critical.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogError(Guid sessionId, string message, params object[] args);

        /// <summary>
        /// Logs an application exception that could be handled by the application
        /// yet might indicate an application bug.
        /// </summary>
        /// <param name="exception">an exception to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogWarning(Exception exception, params object[] args);

        /// <summary>
        /// Logs an application exception that could be handled by the application
        /// yet might indicate an application bug.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="exception">an exception to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogWarning(Guid sessionId, Exception exception, params object[] args);

        /// <summary>
        /// Logs an application event that could be handled by the application
        /// yet might indicate an application bug.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogWarning(string message, params object[] args);

        /// <summary>
        /// Logs an application event that could be handled by the application
        /// yet might indicate an application bug.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogWarning(Guid sessionId, string message, params object[] args);

        /// <summary>
        /// Logs an application event that could be of general interest, e.g. user loggen in.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogInfo(string message, params object[] args);

        /// <summary>
        /// Logs an application event that could be of general interest, e.g. user loggen in.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogInfo(Guid sessionId, string message, params object[] args);

        /// <summary>
        /// Logs an application exception (typically business logic related),
        /// that could be safely handled either by the application or by the user,
        /// yet could be useful for debugging. 
        /// </summary>
        /// <param name="exception">an exception to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogDebug(Exception exception, params object[] args);

        /// <summary>
        /// Logs an application exception (typically business logic related),
        /// that could be safely handled either by the application or by the user,
        /// yet could be useful for debugging. 
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="exception">an exception to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogDebug(Guid sessionId, Exception exception, params object[] args);

        /// <summary>
        /// Logs an application event that could be useful for debugging.
        /// </summary>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogDebug(string message, params object[] args);

        /// <summary>
        /// Logs an application event that could be useful for debugging.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">an event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogDebug(Guid sessionId, string message, params object[] args);

        /// <summary>
        /// Logs method entry data for debugging.
        /// </summary>
        /// <param name="ownerType">a type that declares the method</param>
        /// <param name="methodName">a name of the method</param>
        /// <param name="methodParams">parameter values that has been passed to the method</param>
        void LogMethodEntry(Type ownerType, string methodName, params object[] methodParams);

        /// <summary>
        /// Logs method entry data for debugging.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="ownerType">a type that declares the method</param>
        /// <param name="methodName">a name of the method</param>
        /// <param name="methodParams">parameter values that has been passed to the method</param>
        void LogMethodEntry(Guid sessionId, Type ownerType, string methodName, params object[] methodParams);

        /// <summary>
        /// Logs method (successful) exit data for debugging.
        /// </summary>
        /// <param name="ownerType">a type that declares the method</param>
        /// <param name="methodName">a name of the method</param>
        /// <param name="returnValue">a value returned by the method</param>
        void LogMethodExit(Type ownerType, string methodName, object returnValue = null);

        /// <summary>
        /// Logs method (successful) exit data for debugging.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="ownerType">a type that declares the method</param>
        /// <param name="methodName">a name of the method</param>
        /// <param name="returnValue">a value returned by the method</param>
        void LogMethodExit(Guid sessionId, Type ownerType, string methodName, object returnValue = null);

        /// <summary>
        /// Logs a security related application exception (e.g. forged credentials),
        /// that could be safely handled either by the application or by the user,
        /// yet could be useful for managing app security. 
        /// </summary>
        /// <param name="exception">a security related exception to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogSecurityIssue(Exception exception, params object[] args);

        /// <summary>
        /// Logs a security related application exception (e.g. forged credentials),
        /// that could be safely handled either by the application or by the user,
        /// yet could be useful for managing app security. 
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="exception">a security related exception to log</param>
        /// <param name="args">any data that needs to be logged along the exception</param>
        void LogSecurityIssue(Guid sessionId, Exception exception, params object[] args);

        /// <summary>
        /// Logs a security related event (e.g. failed login attempt)
        /// that could be safely handled either by the application or by the user,
        /// yet could be useful for managing app security.
        /// </summary>
        /// <param name="message">a security related event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogSecurityIssue(string message, params object[] args);

        /// <summary>
        /// Logs a security related event (e.g. failed login attempt)
        /// that could be safely handled either by the application or by the user,
        /// yet could be useful for managing app security.
        /// </summary>
        /// <param name="sessionId">the session the event belongs to (<see cref="Authorization.Identity.CarmaIdentity.SessionId"/>)</param>
        /// <param name="message">a security related event description to log</param>
        /// <param name="args">any data that needs to be logged along the event description</param>
        void LogSecurityIssue(Guid sessionId, string message, params object[] args);
    }
}
