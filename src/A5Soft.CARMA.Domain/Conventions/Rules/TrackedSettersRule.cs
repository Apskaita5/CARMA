using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks the property setters of domain objects by their IL (<see cref="CarmaRules.TrackedSetters"/>).
    /// </summary>
    internal sealed class TrackedSettersRule : IConventionRule
    {
        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        private const int MaxDepth = 3;

        // the value setters: the property's field is passed by ref, its name last
        private static readonly HashSet<string> ValueSetters = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetPropertyValue", "SetEnumPropertyValue", "SetLookupPropertyValue", "SetChildPropertyValue",
            "SetObjectPropertyValue"
        };
        // the setters of a child, which hook it
        private static readonly HashSet<string> ChildSetters = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetChildPropertyValue", "SetChildField"
        };
        // the setters generic in the value type, which takes any type
        private static readonly HashSet<string> TypedSetters = new HashSet<string>(StringComparer.Ordinal)
        {
            "SetObjectPropertyValue", "ApplyValue"
        };
        // the methods that track a change
        private static readonly HashSet<string> Tracking = new HashSet<string>(ValueSetters, StringComparer.Ordinal)
        {
            "ApplyValue", "PropertyHasChanged", "PropertiesHaveChanged", "MarkDirty"
        };
        // the suspensions, disposed to end them
        private static readonly HashSet<string> Suspensions = new HashSet<string>(StringComparer.Ordinal)
        {
            "SuspendValidation", "SuspendBindings"
        };
        // the value types rounded by a value setter's digits
        private static readonly HashSet<Type> Rounded = new HashSet<Type>
        {
            typeof(decimal), typeof(double), typeof(float)
        };


        public string Name => CarmaRules.TrackedSetters;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types.Where(t => t.IsClass && t.IsDomainObject()))
            {
                foreach (var property in type.GetProperties(DeclaredInstance)
                    .Where(p => p.GetIndexParameters().Length < 1))
                {
                    var setter = property.GetSetMethod(true);
                    if (null == setter || setter.IsPrivate || setter.IsAbstract) continue;
                    // an auto-property is DomainObjectShape's
                    if (null != type.GetField($"<{property.Name}>k__BackingField", DeclaredInstance)) continue;

                    CheckSetter(context, type, property, setter);
                }

                CheckSuspensions(context, type);
            }
        }

        // every suspension a method of the type begins is disposed in a finally block (or returned to the caller)
        private void CheckSuspensions(ConventionContext context, Type type)
        {
            const BindingFlags declared = DeclaredInstance | BindingFlags.Static;

            foreach (var method in type.GetMethods(declared).Cast<MethodBase>().Concat(type.GetConstructors(declared)))
            {
                if (method.IsAbstract) continue;
                var instructions = ILReader.Read(method);

                for (var i = 0; i < instructions.Count; i++)
                {
                    if (!instructions[i].IsCall) continue;
                    var called = ILReader.ResolveMethod(method, instructions[i]) as MethodInfo;
                    if (null == called || !Suspensions.Contains(called.Name) || !IsFrameworkDeclared(called)
                        || called.ReturnType != typeof(IDisposable)) continue;

                    // returned: the caller's to dispose
                    if (i + 1 < instructions.Count && instructions[i + 1].OpCode == OpCodes.Ret) continue;

                    var local = i + 1 < instructions.Count ? StoredLocal(instructions[i + 1]) : null;
                    if (null != local && IsDisposedInFinally(method, instructions, local.Value)) continue;

                    context.Report(this, type, method, method.Name, $"does not dispose the result of " +
                        $"{called.Name}() in a finally block: use a using statement, or the object is left without " +
                        $"{(called.Name == "SuspendValidation" ? "validation" : "notifications")} when anything throws",
                        ConventionSeverity.Warning);
                }
            }
        }

        // a finally block loads the local and calls Dispose
        private static bool IsDisposedInFinally(MethodBase method, IReadOnlyList<ILInstruction> instructions, int local)
        {
            var clauses = method.GetMethodBody()?.ExceptionHandlingClauses;
            if (null == clauses) return false;

            foreach (var clause in clauses.Where(c => c.Flags == ExceptionHandlingClauseOptions.Finally))
            {
                var handler = instructions.Where(x => x.Offset >= clause.HandlerOffset
                    && x.Offset < clause.HandlerOffset + clause.HandlerLength).ToList();
                if (handler.Any(x => LoadedLocal(x) == local) && handler.Any(x => x.IsCall
                    && ILReader.ResolveMethod(method, x)?.Name == nameof(IDisposable.Dispose))) return true;
            }
            return false;
        }

        private static int? StoredLocal(ILInstruction instruction)
        {
            if (instruction.OpCode == OpCodes.Stloc_0) return 0;
            if (instruction.OpCode == OpCodes.Stloc_1) return 1;
            if (instruction.OpCode == OpCodes.Stloc_2) return 2;
            if (instruction.OpCode == OpCodes.Stloc_3) return 3;
            if (instruction.OpCode == OpCodes.Stloc_S || instruction.OpCode == OpCodes.Stloc) return instruction.Operand;
            return null;
        }

        private static int? LoadedLocal(ILInstruction instruction)
        {
            if (instruction.OpCode == OpCodes.Ldloc_0) return 0;
            if (instruction.OpCode == OpCodes.Ldloc_1) return 1;
            if (instruction.OpCode == OpCodes.Ldloc_2) return 2;
            if (instruction.OpCode == OpCodes.Ldloc_3) return 3;
            if (instruction.OpCode == OpCodes.Ldloc_S || instruction.OpCode == OpCodes.Ldloc) return instruction.Operand;
            return null;
        }

        private void CheckSetter(ConventionContext context, Type type, PropertyInfo property, MethodInfo setter)
        {
            var instructions = ILReader.Read(setter);
            if (instructions.Count < 1) return;

            if (!Calls(setter, instructions, Tracking, 0, new HashSet<MethodBase>()))
            {
                context.Report(this, type, property, property.Name, "has a setter that calls no value setter " +
                    "(Set…PropertyValue) nor PropertyHasChanged: its changes are not tracked");
                return;
            }

            // a child property is set by the child setter, which hooks the child
            var childField = type.FindChildField(property.Name);
            var unhookedChild = null != childField
                && !Calls(setter, instructions, ChildSetters, 0, new HashSet<MethodBase>());
            if (unhookedChild)
                context.Report(this, type, property, property.Name, $"sets a child (field {childField.Name} is marked " +
                    "[ChildField]) without SetChildPropertyValue: the child is not hooked (no parent, nothing cascades)");

            var shortName = property.Name.Substring(property.Name.LastIndexOf('.') + 1);
            var getterField = GetReturnedField(property);
            for (var i = 0; i < instructions.Count; i++)
            {
                if (!instructions[i].IsCall) continue;
                var called = ILReader.ResolveMethod(setter, instructions[i]);
                if (!IsFrameworkMember(called)) continue;

                // a generic setter for any type: not for a child nor a lookup, which have setters of their own
                if (TypedSetters.Contains(called.Name) && called.IsGenericMethod)
                {
                    var valueType = called.GetGenericArguments()[0];
                    // a child property set so is reported once, as such
                    if (typeof(ITrackState).IsAssignableFrom(valueType))
                    {
                        if (!unhookedChild) context.Report(this, type, property, property.Name,
                            $"sets a child ({valueType.Name}) by {called.Name}: set it by SetChildPropertyValue, " +
                            "which hooks it");
                    }
                    else if (valueType.IsLookup()) context.Report(this, type, property, property.Name,
                        $"sets a lookup ({valueType.Name}) by {called.Name}: set it by SetLookupPropertyValue, which " +
                        "compares lookups by the entity they reference");
                    else if (called.Name == "SetObjectPropertyValue" && valueType.IsGenericType
                        && valueType.GetGenericTypeDefinition() == typeof(DomainEntityIdentity<>))
                        context.Report(this, type, property, property.Name, $"sets an identity " +
                            $"({valueType.Name.Substring(0, valueType.Name.IndexOf('`'))}<" +
                            $"{valueType.GetGenericArguments()[0].Name}>) by SetObjectPropertyValue, which compares by " +
                            "instance (an equal identity marks the object dirty): set it by SetPropertyValue, which " +
                            "compares identities by value");
                }

                if (!ValueSetters.Contains(called.Name)) continue;

                // the name, passed last: a literal loaded just before the call
                var name = i > 0 ? ILReader.ResolveString(setter, instructions[i - 1]) : null;
                if (null != name && name != shortName) context.Report(this, type, property, property.Name,
                    $"passes property name \"{name}\" to {called.Name}, while it sets property {shortName}");

                // the field, passed first by ref: the first field address loaded since the previous call
                var start = i - 1;
                while (start >= 0 && !instructions[start].IsCall) start--;
                var stored = instructions.Skip(start + 1).Take(i - start - 1)
                    .Where(x => x.OpCode == OpCodes.Ldflda)
                    .Select(x => ILReader.ResolveField(setter, x))
                    .FirstOrDefault(f => null != f);
                if (null != stored && null != getterField && !SameField(stored, getterField))
                    context.Report(this, type, property, property.Name, $"stores field {stored.Name}, while its " +
                        $"getter returns field {getterField.Name}");
                CheckRoundOrder(context, type, property, shortName, setter, instructions, start, i, called);
            }
        }

        // the digits of a decimal, double or float setter, passed as a constant right after the value, are the
        // property's round order as its [DataKind] declares (unless it declares none)
        private void CheckRoundOrder(ConventionContext context, Type type, PropertyInfo property, string shortName,
            MethodInfo setter, IReadOnlyList<ILInstruction> instructions, int start, int call, MethodBase called)
        {
            var parameters = called.GetParameters();
            if (parameters.Length < 3 || parameters[2].ParameterType != typeof(int) || parameters[2].Name != "digits")
                return;
            var valueType = parameters[0].ParameterType.GetElementType();
            if (null == valueType) return;
            if (!Rounded.Contains(Nullable.GetUnderlyingType(valueType) ?? valueType)) return;

            // the field's address, the value (one instruction: the setter's own value), the digits
            var field = -1;
            for (var j = start + 1; j < call; j++)
            {
                if (instructions[j].OpCode != OpCodes.Ldflda) continue;
                field = j;
                break;
            }
            if (field < 0 || field + 2 >= call) return;
            var digits = Int32Constant(instructions[field + 2]);
            if (null == digits) return;

            int? roundOrder;
            try
            {
                roundOrder = context.Metadata.GetEntityMetadata(type).GetPropertyMetadata(shortName)?.RoundOrder;
            }
            catch (Exception)
            {
                return;   // invalid metadata: Carma.DomainMetadata's
            }

            if (roundOrder.HasValue && roundOrder.Value != digits.Value)
                context.Report(this, type, property, property.Name, $"passes round order {digits} to " +
                    $"{called.Name}, while its [DataKind] declares {roundOrder}: the value is compared and stored at " +
                    "one precision and validated and shown at another");
        }

        private static int? Int32Constant(ILInstruction instruction)
        {
            var opCode = instruction.OpCode;
            if (opCode == OpCodes.Ldc_I4_M1) return -1;
            if (opCode == OpCodes.Ldc_I4_0) return 0;
            if (opCode == OpCodes.Ldc_I4_1) return 1;
            if (opCode == OpCodes.Ldc_I4_2) return 2;
            if (opCode == OpCodes.Ldc_I4_3) return 3;
            if (opCode == OpCodes.Ldc_I4_4) return 4;
            if (opCode == OpCodes.Ldc_I4_5) return 5;
            if (opCode == OpCodes.Ldc_I4_6) return 6;
            if (opCode == OpCodes.Ldc_I4_7) return 7;
            if (opCode == OpCodes.Ldc_I4_8) return 8;
            if (opCode == OpCodes.Ldc_I4_S) return unchecked((sbyte)instruction.Operand);
            if (opCode == OpCodes.Ldc_I4) return instruction.Operand;
            return null;
        }

        // calls one of the framework's methods named, directly or through a method or property setter of the app's
        // domain object (a few levels deep)
        private bool Calls(MethodBase method, IReadOnlyList<ILInstruction> instructions, HashSet<string> names,
            int depth, HashSet<MethodBase> visited)
        {
            if (!visited.Add(method)) return false;

            foreach (var instruction in instructions.Where(x => x.IsCall || x.OpCode == OpCodes.Ldftn))
            {
                var called = ILReader.ResolveMethod(method, instruction);
                if (null == called) continue;
                if (IsFrameworkMember(called))
                {
                    if (names.Contains(called.Name)) return true;
                    continue;
                }

                if (depth < MaxDepth && null != called.DeclaringType && called.DeclaringType.IsDomainObject()
                    && Calls(called, ILReader.Read(called), names, depth + 1, visited)) return true;
            }
            return false;
        }

        private static FieldInfo GetReturnedField(PropertyInfo property)
        {
            var getter = property.GetGetMethod(true);
            if (null == getter) return null;

            var loaded = ILReader.Read(getter).Where(x => x.OpCode == OpCodes.Ldfld).ToList();
            return loaded.Count == 1 ? ILReader.ResolveField(getter, loaded[0]) : null;
        }

        private static bool SameField(FieldInfo first, FieldInfo second)
            => first.MetadataToken == second.MetadataToken && first.Module == second.Module;

        private static bool IsFrameworkMember(MethodBase method)
            => null != method && null != method.DeclaringType && method.DeclaringType.IsFrameworkType()
                && method.DeclaringType.IsDomainObject();

        // a framework method of a domain object or of its bindable base
        private static bool IsFrameworkDeclared(MethodBase method)
            => null != method.DeclaringType && method.DeclaringType.IsFrameworkType()
                && (method.DeclaringType.IsDomainObject() || method.DeclaringType == typeof(BindableBase));
    }
}