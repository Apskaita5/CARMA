using System;
using System.Globalization;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// Fills the texts the actions show.
    /// </summary>
    internal static class ActionTexts
    {
        /// <summary>
        /// Fills <c>{0}</c> of a text, if it has it; a text that is not a valid format string is shown as is.
        /// </summary>
        internal static string Fill(string text, object value)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains("{0")) return text;
            try
            {
                return string.Format(CultureInfo.CurrentCulture, text, value);
            }
            catch (FormatException)
            {
                return text;
            }
        }
    }
}
