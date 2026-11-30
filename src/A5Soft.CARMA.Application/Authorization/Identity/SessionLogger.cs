using System;

namespace A5Soft.CARMA.Application.Authorization.Identity
{
    /// <summary>
    /// The logger of a scope (<see cref="IAuthenticationStateProvider.Logger"/>): passes every entry to the app's
    /// logger with the session of the scope's identity (<see cref="CarmaIdentity.SessionId"/>), read when the entry is
    /// logged; without a session (an anonymous scope) it logs plainly. An entry that names its session itself is
    /// passed as it is.
    /// </summary>
    internal sealed class SessionLogger : ILogger
    {
        private readonly ILogger _inner;
        private readonly IAuthenticationStateProvider _authentication;


        /// <summary>Creates the logger of a scope.</summary>
        /// <param name="inner">the app's logger</param>
        /// <param name="authentication">the scope's identity holder</param>
        internal SessionLogger(ILogger inner, IAuthenticationStateProvider authentication)
        {
            _inner = inner ?? throw new ArgumentNullException(nameof(inner));
            _authentication = authentication ?? throw new ArgumentNullException(nameof(authentication));
        }


        /// <summary>Gets the session of the scope's identity right now; <see cref="Guid.Empty"/> for none.</summary>
        private Guid SessionId => _authentication.Identity?.SessionId ?? Guid.Empty;


        public void LogCritical(Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogCritical(exception, args);
            else _inner.LogCritical(sessionId, exception, args);
        }

        public void LogCritical(Guid sessionId, Exception exception, params object[] args)
            => _inner.LogCritical(sessionId, exception, args);

        public void LogCritical(string message, Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogCritical(message, exception, args);
            else _inner.LogCritical(sessionId, message, exception, args);
        }

        public void LogCritical(Guid sessionId, string message, Exception exception, params object[] args)
            => _inner.LogCritical(sessionId, message, exception, args);

        public void LogCritical(string message, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogCritical(message, args);
            else _inner.LogCritical(sessionId, message, args);
        }

        public void LogCritical(Guid sessionId, string message, params object[] args)
            => _inner.LogCritical(sessionId, message, args);

        public void LogError(Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogError(exception, args);
            else _inner.LogError(sessionId, exception, args);
        }

        public void LogError(Guid sessionId, Exception exception, params object[] args)
            => _inner.LogError(sessionId, exception, args);

        public void LogError(string message, Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogError(message, exception, args);
            else _inner.LogError(sessionId, message, exception, args);
        }

        public void LogError(Guid sessionId, string message, Exception exception, params object[] args)
            => _inner.LogError(sessionId, message, exception, args);

        public void LogError(string message, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogError(message, args);
            else _inner.LogError(sessionId, message, args);
        }

        public void LogError(Guid sessionId, string message, params object[] args)
            => _inner.LogError(sessionId, message, args);

        public void LogWarning(Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogWarning(exception, args);
            else _inner.LogWarning(sessionId, exception, args);
        }

        public void LogWarning(Guid sessionId, Exception exception, params object[] args)
            => _inner.LogWarning(sessionId, exception, args);

        public void LogWarning(string message, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogWarning(message, args);
            else _inner.LogWarning(sessionId, message, args);
        }

        public void LogWarning(Guid sessionId, string message, params object[] args)
            => _inner.LogWarning(sessionId, message, args);

        public void LogInfo(string message, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogInfo(message, args);
            else _inner.LogInfo(sessionId, message, args);
        }

        public void LogInfo(Guid sessionId, string message, params object[] args)
            => _inner.LogInfo(sessionId, message, args);

        public void LogDebug(Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogDebug(exception, args);
            else _inner.LogDebug(sessionId, exception, args);
        }

        public void LogDebug(Guid sessionId, Exception exception, params object[] args)
            => _inner.LogDebug(sessionId, exception, args);

        public void LogDebug(string message, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogDebug(message, args);
            else _inner.LogDebug(sessionId, message, args);
        }

        public void LogDebug(Guid sessionId, string message, params object[] args)
            => _inner.LogDebug(sessionId, message, args);

        public void LogMethodEntry(Type ownerType, string methodName, params object[] methodParams)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogMethodEntry(ownerType, methodName, methodParams);
            else _inner.LogMethodEntry(sessionId, ownerType, methodName, methodParams);
        }

        public void LogMethodEntry(Guid sessionId, Type ownerType, string methodName, params object[] methodParams)
            => _inner.LogMethodEntry(sessionId, ownerType, methodName, methodParams);

        public void LogMethodExit(Type ownerType, string methodName, object returnValue = null)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogMethodExit(ownerType, methodName, returnValue);
            else _inner.LogMethodExit(sessionId, ownerType, methodName, returnValue);
        }

        public void LogMethodExit(Guid sessionId, Type ownerType, string methodName, object returnValue = null)
            => _inner.LogMethodExit(sessionId, ownerType, methodName, returnValue);

        public void LogSecurityIssue(Exception exception, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogSecurityIssue(exception, args);
            else _inner.LogSecurityIssue(sessionId, exception, args);
        }

        public void LogSecurityIssue(Guid sessionId, Exception exception, params object[] args)
            => _inner.LogSecurityIssue(sessionId, exception, args);

        public void LogSecurityIssue(string message, params object[] args)
        {
            var sessionId = SessionId;
            if (sessionId == Guid.Empty) _inner.LogSecurityIssue(message, args);
            else _inner.LogSecurityIssue(sessionId, message, args);
        }

        public void LogSecurityIssue(Guid sessionId, string message, params object[] args)
            => _inner.LogSecurityIssue(sessionId, message, args);
    }
}
