using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Architecture
{
    // the namespaces of the Domain assembly that must not depend on others: in signatures, fields, base types and
    // method bodies (documentation links compile to nothing and do not count)
    public class NamespaceBoundaryTests
    {
        private static readonly Assembly Domain = typeof(DomainObject<>).Assembly;

        public static IEnumerable<object[]> Boundaries()
        {
            yield return new object[] { "A5Soft.CARMA.Domain.Rules", "A5Soft.CARMA.Domain.Rules.DataAnnotations" };
            yield return new object[] { "A5Soft.CARMA.Domain.Metadata", "A5Soft.CARMA.Domain.Metadata.DataAnnotations" };
        }

        [Theory]
        [MemberData(nameof(Boundaries))]
        public void Namespace_DoesNotReferenceTheForbiddenOne(string ns, string forbidden)
        {
            var references = BoundaryScanner.Find(Domain, ns, forbidden);

            Assert.True(references.Count < 1, string.Join(Environment.NewLine, references));
        }

        [Fact]
        public void DomainAssembly_ReferencesNoApplicationAssembly()
        {
            Assert.DoesNotContain(Domain.GetReferencedAssemblies(),
                a => a.Name.StartsWith("A5Soft.CARMA.Application", StringComparison.Ordinal));
        }

        [Fact]
        public void Scanner_FindsAReferenceInASignatureAndInAMethodBody()
        {
            // the validation fixtures use the DataAnnotations rules in signatures and in bodies
            var references = BoundaryScanner.Find(typeof(NamespaceBoundaryTests).Assembly,
                "A5Soft.CARMA.Domain.Tests.Fixtures.Validation", "A5Soft.CARMA.Domain.Rules.DataAnnotations");

            Assert.Contains(references, r => r.Contains("base type"));
            Assert.Contains(references, r => r.Contains("body of"));
        }
    }

    /// <summary>
    /// Finds the references of the types of one namespace (not its sub-namespaces) to the types of another namespace
    /// (and its sub-namespaces): base types, interfaces, fields, properties, method signatures and the types, methods and
    /// fields that method bodies use.
    /// </summary>
    internal static class BoundaryScanner
    {
        private const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;

        private static readonly Dictionary<short, OpCode> OpCodesByValue = typeof(OpCodes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(f => (OpCode)f.GetValue(null))
            .ToDictionary(o => o.Value);

        public static IReadOnlyList<string> Find(Assembly assembly, string ns, string forbidden)
        {
            var result = new List<string>();
            foreach (var type in assembly.GetTypes().Where(t => t.Namespace == ns))
            {
                void Check(Type referenced, string where)
                {
                    foreach (var part in Expand(referenced))
                        if (IsForbidden(part, forbidden)) result.Add($"{type.FullName}: {where} uses {part.FullName}");
                }

                Check(type.BaseType, "base type");
                foreach (var i in type.GetInterfaces()) Check(i, "interface");
                foreach (var field in type.GetFields(Declared)) Check(field.FieldType, "field " + field.Name);
                foreach (var property in type.GetProperties(Declared)) Check(property.PropertyType, "property " + property.Name);
                foreach (var method in type.GetMethods(Declared).Cast<MethodBase>().Concat(type.GetConstructors(Declared)))
                {
                    if (method is MethodInfo info) Check(info.ReturnType, "return of " + method.Name);
                    foreach (var parameter in method.GetParameters()) Check(parameter.ParameterType, "parameter of " + method.Name);
                    foreach (var used in UsedInBody(method)) Check(used, "body of " + method.Name);
                }
            }
            return result.Distinct().ToList();
        }

        private static bool IsForbidden(Type type, string forbidden)
            => null != type.Namespace && (type.Namespace == forbidden || type.Namespace.StartsWith(forbidden + ".", StringComparison.Ordinal));

        // a type with its element and generic argument types
        private static IEnumerable<Type> Expand(Type type)
        {
            if (null == type) yield break;
            if (type.HasElementType)
            {
                foreach (var t in Expand(type.GetElementType())) yield return t;
                yield break;
            }
            if (type.IsGenericParameter) yield break;
            yield return type;
            if (type.IsGenericType)
                foreach (var argument in type.GetGenericArguments())
                    foreach (var t in Expand(argument)) yield return t;
        }

        // the types a method body refers to: the declaring types of the methods and fields it uses, and the types it
        // names (casts, new arrays, typeof)
        private static IEnumerable<Type> UsedInBody(MethodBase method)
        {
            byte[] il;
            try
            {
                il = method.GetMethodBody()?.GetILAsByteArray();
            }
            catch (Exception)
            {
                yield break;
            }
            if (null == il) yield break;

            var typeArguments = method.DeclaringType?.IsGenericType == true ? method.DeclaringType.GetGenericArguments() : null;
            var methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : null;

            for (var position = 0; position < il.Length;)
            {
                OpCode opCode;
                if (il[position] == 0xFE)
                {
                    opCode = OpCodesByValue[(short)(0xFE00 | il[position + 1])];
                    position += 2;
                }
                else opCode = OpCodesByValue[il[position++]];

                switch (opCode.OperandType)
                {
                    case OperandType.InlineMethod:
                    case OperandType.InlineField:
                    case OperandType.InlineType:
                    case OperandType.InlineTok:
                        var token = BitConverter.ToInt32(il, position);
                        MemberInfo member = null;
                        try
                        {
                            member = method.Module.ResolveMember(token, typeArguments, methodArguments);
                        }
                        catch (Exception)
                        {
                            // a token that cannot be resolved here (e.g. an open generic context): skipped
                        }
                        if (member is Type named) yield return named;
                        else if (member is MethodBase called)
                        {
                            yield return called.DeclaringType;
                            if (called is MethodInfo calledInfo)
                            {
                                yield return calledInfo.ReturnType;
                                if (calledInfo.IsGenericMethod)
                                    foreach (var argument in calledInfo.GetGenericArguments()) yield return argument;
                            }
                        }
                        else if (member is FieldInfo field)
                        {
                            yield return field.DeclaringType;
                            yield return field.FieldType;
                        }
                        position += 4;
                        break;
                    case OperandType.InlineSwitch:
                        position += 4 + 4 * BitConverter.ToInt32(il, position);
                        break;
                    case OperandType.InlineNone:
                        break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar:
                        position += 1;
                        break;
                    case OperandType.InlineVar:
                        position += 2;
                        break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR:
                        position += 8;
                        break;
                    default:
                        position += 4;
                        break;
                }
            }
        }
    }
}
