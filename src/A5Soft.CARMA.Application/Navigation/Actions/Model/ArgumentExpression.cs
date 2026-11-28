using System;
using System.Linq.Expressions;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// Reads the type an argument expression gives (for the startup check against the use case method), and compiles it.
    /// </summary>
    internal static class ArgumentExpression
    {
        internal static (Type Type, Func<TSource, object> Compiled) Of<TSource>(Expression<Func<TSource, object>> argument)
        {
            if (null == argument) throw new ArgumentNullException(nameof(argument));

            var body = argument.Body;
            while (body is UnaryExpression unary && body.Type == typeof(object)
                && (body.NodeType == ExpressionType.Convert || body.NodeType == ExpressionType.ConvertChecked))
                body = unary.Operand;   // the boxing the lambda added, not a cast of the declaration's

            return (body.Type, argument.Compile());
        }
    }
}
