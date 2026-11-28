using A5Soft.CARMA.Application.Authorization.Authorizers;
using A5Soft.CARMA.Application.Authorization.Identity;
using A5Soft.CARMA.Application.IoC.Plugins;
using A5Soft.CARMA.Application.Navigation.Forms;
using A5Soft.CARMA.Domain.Metadata;
using System;
using System.Globalization;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// Keeps the <see cref="ActionScope"/> of a scope's current identity and UI culture, starting a new one when either
    /// changed (a refreshed identity, e.g. after its permissions changed; another culture). Thread safe: the scope is
    /// replaced, never changed, but for its lazily filled entries.
    /// </summary>
    internal sealed class ActionScopeCache
    {
        private readonly IAuthenticationStateProvider _authentication;
        private readonly IAuthorizationProvider _authorization;
        private readonly IMetadataProvider _metadata;
        private readonly PluginCatalog _plugins;
        private readonly ActionCatalog _actions;
        private readonly IFormResolver _forms;
        private volatile ActionScope _current;


        internal ActionScopeCache(IAuthenticationStateProvider authentication, IAuthorizationProvider authorization,
            IMetadataProvider metadata, PluginCatalog plugins, ActionCatalog actions, IFormResolver forms)
        {
            _authentication = authentication ?? throw new ArgumentNullException(nameof(authentication));
            _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
            _metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            _plugins = plugins ?? throw new ArgumentNullException(nameof(plugins));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _forms = forms ?? throw new ArgumentNullException(nameof(forms));
        }


        /// <summary>Gets the metadata provider the scope's texts come from.</summary>
        internal IMetadataProvider Metadata => _metadata;

        /// <summary>
        /// Gets the scope of the current identity and UI culture, after checking (once) the actions against the use case
        /// metadata.
        /// </summary>
        internal ActionScope Current
        {
            get
            {
                _actions.CheckMetadata(_metadata);

                var identity = _authentication.Identity;
                var culture = CultureInfo.CurrentUICulture.Name;
                var current = _current;
                if (null != current && ReferenceEquals(current.Identity, identity) && current.Culture == culture)
                    return current;

                current = new ActionScope(_authorization, _metadata, _plugins, _actions, _forms, identity, culture);
                _current = current;
                return current;
            }
        }
    }
}
