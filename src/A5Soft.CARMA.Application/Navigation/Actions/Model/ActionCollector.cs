using System;
using System.Collections.Generic;

namespace A5Soft.CARMA.Application.Navigation.Actions.Model
{
    /// <summary>
    /// Collects what one declaration class declares.
    /// </summary>
    internal sealed class ActionCollector
    {
        internal ActionCollector(Type declaringType)
        {
            DeclaringType = declaringType;
        }


        internal Type DeclaringType { get; }

        internal List<ActionDeclaration> Actions { get; } = new List<ActionDeclaration>();

        internal List<RowShape> Rows { get; } = new List<RowShape>();


        internal ActionDeclaration Add(ActionTargetKind targetKind, Type targetType, Type queryUseCaseType,
            ActionKind kind, Type useCaseType, bool isBulk = false, bool isRepeated = false)
        {
            var action = new ActionDeclaration(targetKind, targetType, queryUseCaseType, kind, useCaseType, isBulk,
                isRepeated, DeclaringType);
            Actions.Add(action);
            return action;
        }

        internal static void Require(bool condition, ActionDeclaration action, string message)
        {
            if (!condition) throw new InvalidOperationException($"{action.UseCaseType.Name}: {message}");
        }
    }
}
