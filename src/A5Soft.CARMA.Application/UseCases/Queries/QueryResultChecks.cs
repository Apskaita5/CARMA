using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.UseCases.Queries
{
    /// <summary>
    /// The checks of what a query use case's local run returns: never null, and a list never holds a null row.
    /// </summary>
    internal static class QueryResultChecks
    {
        /// <summary>
        /// Checks a single result: null is refused (not found is the app's business exception, thrown by the query).
        /// </summary>
        /// <exception cref="InvalidOperationException">the result is null</exception>
        public static TResult CheckSingle<TResult>(TResult result, Type useCase) where TResult : class
            => result ?? throw new InvalidOperationException($"{useCase.FullName} returned no {typeof(TResult).Name} " +
                "(null): DoQueryAsync throws the app's business exception when the data is not found.");

        /// <summary>
        /// Checks a list result: null and null rows are refused (none is an empty list).
        /// </summary>
        /// <exception cref="InvalidOperationException">the list is null, or holds a null row</exception>
        public static List<TItem> CheckList<TItem>(List<TItem> result, Type useCase) where TItem : class
        {
            if (null == result) throw new InvalidOperationException($"{useCase.FullName} returned no list of " +
                $"{typeof(TItem).Name} (null): DoQueryAsync returns an empty list for none.");

            var index = result.IndexOf(null);
            if (index > -1) throw new InvalidOperationException($"{useCase.FullName} returned a list of " +
                $"{typeof(TItem).Name} with a null row (at {index}).");

            return result;
        }
    }
}
