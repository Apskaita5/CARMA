using System;
using System.Globalization;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// Sets the current culture and UI culture, and restores both when disposed: for message, text and number
    /// formatting cases. The cases that use it are in the non-parallel "Culture" collection.
    /// </summary>
    public sealed class CultureScope : IDisposable
    {
        private readonly CultureInfo _culture;
        private readonly CultureInfo _uiCulture;

        public CultureScope(string name)
        {
            _culture = CultureInfo.CurrentCulture;
            _uiCulture = CultureInfo.CurrentUICulture;
            var culture = CultureInfo.GetCultureInfo(name);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        public void Dispose()
        {
            CultureInfo.CurrentCulture = _culture;
            CultureInfo.CurrentUICulture = _uiCulture;
        }
    }

    /// <summary>
    /// The cases that switch the current culture run one at a time.
    /// </summary>
    [CollectionDefinition("Culture", DisableParallelization = true)]
    public sealed class CultureCollection { }
}
