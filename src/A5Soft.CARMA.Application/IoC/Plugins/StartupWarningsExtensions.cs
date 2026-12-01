using System;
using System.Linq;

namespace A5Soft.CARMA.Application.IoC.Plugins
{
    /// <summary>
    /// Logs the warnings of the startup rules over the plugins (<see cref="PluginCatalog.Warnings"/>): the IoC manager
    /// checks the plugins before the app's container exists, so no logger can log them then.
    /// </summary>
    public static class StartupWarningsExtensions
    {
        /// <summary>
        /// Logs each warning of the startup rules over the plugins (<see cref="PluginCatalog.Warnings"/>) at warning
        /// level, through the <see cref="ILogger"/> singleton. Call it once, after the app's container is built.
        /// </summary>
        /// <param name="services">the app's container</param>
        /// <returns>the number of warnings logged</returns>
        /// <exception cref="InvalidOperationException">the container has no <see cref="PluginCatalog"/> or no
        /// <see cref="ILogger"/> (it was not composed by <see cref="IoCManagerBase"/>)</exception>
        public static int LogStartupWarnings(this IServiceProvider services)
        {
            if (null == services) throw new ArgumentNullException(nameof(services));

            var catalog = (PluginCatalog)services.GetService(typeof(PluginCatalog)) ?? throw new InvalidOperationException(
                $"The container has no {nameof(PluginCatalog)}: it was not composed by {nameof(IoCManagerBase)}.");
            var logger = (ILogger)services.GetService(typeof(ILogger)) ?? throw new InvalidOperationException(
                $"The container has no {nameof(ILogger)}.");

            var count = 0;
            foreach (var plugin in catalog.Plugins.Where(p => catalog.Warnings.ContainsKey(p)))
                foreach (var warning in catalog.Warnings[plugin])
                {
                    logger.LogWarning($"Plugin {plugin}: {warning}");
                    count++;
                }

            return count;
        }
    }
}
