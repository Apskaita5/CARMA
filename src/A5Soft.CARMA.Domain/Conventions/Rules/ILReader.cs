using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;

// the application's convention rules read IL too (e.g. Carma.LookupDeclared)
[assembly: InternalsVisibleTo("A5Soft.CARMA.Application")]
namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// A minimal reader of a method's IL, for the rules that check what a method body calls and accesses.
    /// </summary>
    internal static class ILReader
    {
        private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null))
            .GroupBy(o => o.Value)
            .ToDictionary(g => g.Key, g => g.First());


        /// <summary>
        /// Reads a method's instructions; empty if it has no body (abstract, extern).
        /// </summary>
        /// <param name="method">the method</param>
        public static IReadOnlyList<ILInstruction> Read(MethodBase method)
        {
            var body = method?.GetMethodBody()?.GetILAsByteArray();
            var result = new List<ILInstruction>();
            if (null == body) return result;

            var position = 0;
            while (position < body.Length)
            {
                var offset = position;
                short value = body[position++];
                if (value == 0xFE && position < body.Length) value = unchecked((short)(0xFE00 | body[position++]));
                if (!OpCodesByValue.TryGetValue(value, out var opCode)) break;   // not IL we understand: stop

                var operand = 0;
                switch (opCode.OperandType)
                {
                    case OperandType.InlineNone:
                        break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        operand = body[position];
                        position += 1;
                        break;
                    case OperandType.InlineVar:
                        operand = BitConverter.ToInt16(body, position);
                        position += 2;
                        break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR:
                        position += 8;
                        break;
                    case OperandType.InlineSwitch:
                        var count = BitConverter.ToInt32(body, position);
                        position += 4 + 4 * count;
                        break;
                    default:   // tokens, 32 bit branches and numbers
                        operand = BitConverter.ToInt32(body, position);
                        position += 4;
                        break;
                }

                result.Add(new ILInstruction(offset, opCode, operand));
            }

            return result;
        }

        /// <summary>
        /// Resolves the method an instruction calls; null if it calls none, or cannot be resolved.
        /// </summary>
        public static MethodBase ResolveMethod(MethodBase context, ILInstruction instruction)
        {
            if (instruction.OpCode.OperandType != OperandType.InlineMethod) return null;
            try
            {
                return context.Module.ResolveMethod(instruction.Operand, GetTypeArguments(context),
                    GetMethodArguments(context));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Resolves the field an instruction accesses; null if it accesses none, or cannot be resolved.
        /// </summary>
        public static FieldInfo ResolveField(MethodBase context, ILInstruction instruction)
        {
            if (instruction.OpCode.OperandType != OperandType.InlineField) return null;
            try
            {
                return context.Module.ResolveField(instruction.Operand, GetTypeArguments(context),
                    GetMethodArguments(context));
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Resolves the string an instruction loads (ldstr); null if it loads none.
        /// </summary>
        public static string ResolveString(MethodBase context, ILInstruction instruction)
        {
            if (instruction.OpCode != OpCodes.Ldstr) return null;
            try
            {
                return context.Module.ResolveString(instruction.Operand);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Type[] GetTypeArguments(MethodBase method)
            => null != method.DeclaringType && method.DeclaringType.IsGenericType
                ? method.DeclaringType.GetGenericArguments() : null;

        private static Type[] GetMethodArguments(MethodBase method)
            => method.IsGenericMethod ? method.GetGenericArguments() : null;
    }

    /// <summary>
    /// An IL instruction: its offset, op code and (token or small) operand.
    /// </summary>
    internal readonly struct ILInstruction
    {
        public ILInstruction(int offset, OpCode opCode, int operand)
        {
            Offset = offset;
            OpCode = opCode;
            Operand = operand;
        }

        public int Offset { get; }

        public OpCode OpCode { get; }

        public int Operand { get; }

        public bool IsCall => OpCode == OpCodes.Call || OpCode == OpCodes.Callvirt;
    }
}
