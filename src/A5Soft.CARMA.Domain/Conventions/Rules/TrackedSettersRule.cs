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
            }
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
            }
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
    }
}