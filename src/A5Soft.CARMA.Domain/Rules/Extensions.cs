using System;

namespace A5Soft.CARMA.Domain.Rules
{
    /// <summary>
    /// Extension methods for common validation tasks.
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// Validates a POCO value by the rules of its actual type (the rules declared on its interfaces included,
        /// whatever <typeparamref name="T"/> is). Returns an empty collection if the value to validate is null or a
        /// string.
        /// </summary>
        /// <typeparam name="T">a type of the value to validate</typeparam>
        /// <param name="validationEngine">the validation engine provider of the scope</param>
        /// <param name="valueToValidate">value to validate</param>
        /// <remarks>Validation on a client is a convenience for the user: the server validates again whatever it
        /// receives, a client can be modified.</remarks>
        public static BrokenRulesCollection ValidatePoco<T>(this IValidationEngineProvider validationEngine,
            T valueToValidate)
        {
            if (null == validationEngine) throw new ArgumentNullException(nameof(validationEngine));

            if (null == valueToValidate) return new BrokenRulesCollection();

            // the actual type: a value passed as object, a base type or an interface has rules of its own
            var pocoType = valueToValidate.GetType();
            if (!pocoType.IsClass || pocoType == typeof(string)) return new BrokenRulesCollection();

            var result = validationEngine.GetValidationEngine(pocoType)
                .GetAllBrokenRules(valueToValidate);

            return new BrokenRulesCollection(result);
        }
    }
}
