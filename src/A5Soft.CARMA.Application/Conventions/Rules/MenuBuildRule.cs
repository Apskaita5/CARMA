using System;
using System.Globalization;
using A5Soft.CARMA.Domain.Conventions;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Builds a menu from the app's container in every culture checked, each in a new scope of a made-up administrator
    /// (<see cref="ContainerProbe"/>); an app without the menu's provider is not checked. Over a container only.
    /// </summary>
    internal abstract class MenuBuildRule : ApplicationConventionRule
    {
        /// <summary>Gets what is built, for the messages.</summary>
        protected abstract string What { get; }

        /// <summary>Gets the provider's service type.</summary>
        protected abstract Type ProviderType { get; }

        /// <summary>Builds the menu.</summary>
        protected abstract void Build(object provider);

        protected override void Check(ApplicationConventionContext context)
        {
            var services = context.ServiceProvider;
            if (null == services) return;

            var uiCulture = CultureInfo.CurrentUICulture;
            var culture = CultureInfo.CurrentCulture;
            try
            {
                foreach (var current in context.Cultures)
                {
                    CultureInfo.CurrentUICulture = current;
                    CultureInfo.CurrentCulture = current;

                    ContainerProbe.InScope(services, (scoped, identity) =>
                    {
                        object provider;
                        try
                        {
                            provider = scoped.GetService(ProviderType);
                        }
                        catch (Exception ex)
                        {
                            context.Report(this, ProviderType, string.Empty,
                                $"cannot be resolved: {ContainerProbe.Describe(ex)}");
                            return;
                        }
                        if (null == provider) return;

                        try
                        {
                            Build(provider);
                        }
                        catch (Exception ex)
                        {
                            context.Report(this, provider.GetType(), string.Empty,
                                $"cannot build the {What} in culture '{current.Name}': {ContainerProbe.Describe(ex)}");
                        }
                    });
                }
            }
            catch (ContainerProbe.SetupException ex)
            {
                context.Report(this, services.GetType(), string.Empty, ex.Message);
            }
            finally
            {
                CultureInfo.CurrentUICulture = uiCulture;
                CultureInfo.CurrentCulture = culture;
            }
        }
    }
}
