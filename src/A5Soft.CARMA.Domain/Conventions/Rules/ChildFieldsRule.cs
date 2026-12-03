using A5Soft.CARMA.Domain.Reflection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace A5Soft.CARMA.Domain.Conventions.Rules
{
    /// <summary>
    /// Checks the child fields of domain objects (<see cref="CarmaRules.ChildFields"/>).
    /// </summary>
    internal sealed class ChildFieldsRule : IConventionRule
    {
        private const BindingFlags DeclaredInstance = BindingFlags.Instance | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;


        public string Name => CarmaRules.ChildFields;

        public ConventionScope Scope => ConventionScope.Both;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types.Where(t => t.IsClass))
            {
                var isDomainObject = type.IsDomainObject();
                foreach (var field in type.GetFields(DeclaredInstance))
                {
                    var attribute = field.GetCustomAttribute<ChildFieldAttribute>();
                    if (null == attribute)
                    {
                        if (isDomainObject && typeof(ITrackState).IsAssignableFrom(field.FieldType))
                            context.Report(this, type, field, field.Name, $"holds a stateful child " +
                                $"({field.FieldType.Name}) but is not marked [ChildField]: its changes, validity and " +
                                "dirtiness do not cascade to the parent");
                        continue;
                    }

                    if (!isDomainObject)
                    {
                        context.Report(this, type, field, field.Name, "is marked [ChildField], but its type is not a " +
                            "domain object (DomainObject<T>): the mark has no effect");
                        continue;
                    }

                    CheckField(context, type, field, attribute.PropertyName);
                }

                if (isDomainObject) CheckOneFieldPerProperty(context, type);
                if (isDomainObject && context.Scope.HasFlag(ConventionScope.UnitTest))
                {
                    CheckListNames(context, type);
                    CheckConstructedChildren(context, type);
                    CheckRegistration(context, type);
                }
            }
        }

        private void CheckField(ConventionContext context, Type type, FieldInfo field, string propertyName)
        {
            var property = type.FindProperty(propertyName);
            if (null == property) context.Report(this, type, field, field.Name,
                $"is marked [ChildField(\"{propertyName}\")], but the type has no property {propertyName}");
            else if (!property.PropertyType.IsAssignableFrom(field.FieldType)) context.Report(this, type, field,
                field.Name, $"is of type {field.FieldType.Name}, which property {propertyName} (of type " +
                $"{property.PropertyType.Name}) cannot return");

            if (!field.FieldType.IsTrackable()) context.Report(this, type, field, field.Name,
                $"is of type {field.FieldType.Name}, which is not trackable (ITrackState, INotifyPropertyChanged, " +
                "IBindingList or INotifyCollectionChanged): marking it [ChildField] has no effect");
        }

        // a child list created as new DomainBindingList<T>(this, "Name", context) and stored in a child field: the name
        // is the field's property (IL: the literal nearest before the newobj, the field of the stfld right after it)
        private void CheckListNames(ConventionContext context, Type type)
        {
            foreach (var method in type.GetConstructors(DeclaredInstance).Cast<MethodBase>()
                .Concat(type.GetMethods(DeclaredInstance)))
            {
                var instructions = ILReader.Read(method);
                for (var i = 0; i < instructions.Count; i++)
                {
                    if (instructions[i].OpCode != OpCodes.Newobj
                        || !IsListWithParent(ILReader.ResolveMethod(method, instructions[i]))) continue;

                    var name = FindLiteral(method, instructions, i);
                    var field = FindStoredField(method, instructions, i);
                    var attribute = field?.GetCustomAttribute<ChildFieldAttribute>();
                    if (null == name || null == attribute
                        || string.Equals(name, attribute.PropertyName, StringComparison.Ordinal)) continue;

                    context.Report(this, type, field, field.Name, $"is marked [ChildField(\"{attribute.PropertyName}\")], " +
                        $"but {method.Name} creates its list with the property name \"{name}\": the list's broken rules " +
                        $"and messages are of the wrong property; use nameof({attribute.PropertyName})");
                }
            }
        }

        // a new stateful object (newobj of an ITrackState type) stored in a field right away: the field is a child field,
        // declared by the child's type (a field declared by an interface or a base type is not tracked as stateful)
        private void CheckConstructedChildren(ConventionContext context, Type type)
        {
            var reported = new HashSet<FieldInfo>();
            foreach (var method in type.GetConstructors(DeclaredInstance).Cast<MethodBase>()
                .Concat(type.GetMethods(DeclaredInstance)))
            {
                var instructions = ILReader.Read(method);
                for (var i = 0; i < instructions.Count; i++)
                {
                    if (instructions[i].OpCode != OpCodes.Newobj) continue;
                    var created = ILReader.ResolveMethod(method, instructions[i])?.DeclaringType;
                    if (null == created || !typeof(ITrackState).IsAssignableFrom(created)) continue;

                    var field = FindStoredField(method, instructions, i);
                    // a field of the type itself: a field of another object is that object's business; a field declared
                    // stateful is checked (marked) above
                    if (null == field || !field.DeclaringType.IsAssignableFrom(type)
                        || typeof(ITrackState).IsAssignableFrom(field.FieldType) || !reported.Add(field)) continue;

                    context.Report(this, type, field, field.Name, null == field.GetCustomAttribute<ChildFieldAttribute>()
                        ? $"is assigned a new stateful child ({created.Name}) in {method.Name}, but is not marked " +
                          "[ChildField]: its changes, validity and dirtiness do not cascade to the parent"
                        : $"is marked [ChildField] and assigned a stateful child ({created.Name}) in {method.Name}, but " +
                          $"is declared as {field.FieldType.Name}: a child field is declared by the child's type, or " +
                          "its dirtiness, validity and rules do not cascade to the parent");
                }
            }
        }

        // a constructor that assigns a child field directly (stfld, not null) calls RegisterCurrentChildValues after
        // the last such assignment: otherwise the child's events never reach the parent
        private void CheckRegistration(ConventionContext context, Type type)
        {
            foreach (var constructor in type.GetConstructors(DeclaredInstance))
            {
                var instructions = ILReader.Read(constructor);
                FieldInfo lastField = null;
                var lastIndex = -1;
                for (var i = 0; i < instructions.Count; i++)
                {
                    if (instructions[i].OpCode != OpCodes.Stfld || (i > 0 && instructions[i - 1].OpCode == OpCodes.Ldnull))
                        continue;
                    var field = ILReader.ResolveField(constructor, instructions[i]);
                    if (null == field?.GetCustomAttribute<ChildFieldAttribute>()) continue;
                    lastField = field;
                    lastIndex = i;
                }
                if (null == lastField) continue;

                var registers = instructions.Skip(lastIndex + 1)
                    .Where(x => x.IsCall)
                    .Select(x => ILReader.ResolveMethod(constructor, x))
                    .Any(m => null != m && m.Name == "RegisterCurrentChildValues"
                        && null != m.DeclaringType && m.DeclaringType.IsGenericTypeOf(typeof(DomainObject<>)));
                if (!registers) context.Report(this, type, lastField, lastField.Name, "is assigned directly in a " +
                    "constructor that does not call RegisterCurrentChildValues after it: the child's events never reach " +
                    "the parent (OnChildChanged, computed totals, binding options); call it after the last child field " +
                    "is assigned");
            }
        }

        private static bool IsListWithParent(MethodBase constructor)
        {
            if (!(constructor is ConstructorInfo) || !constructor.DeclaringType.DerivesFromGeneric(
                typeof(DomainBindingList<>))) return false;
            var parameters = constructor.GetParameters();
            return parameters.Length == 3 && parameters[0].ParameterType == typeof(IDomainObject)
                && parameters[1].ParameterType == typeof(string)
                && parameters[2].ParameterType == typeof(IDomainContext);
        }

        // the string literal among the few instructions before the newobj (the name argument and the context's)
        private static string FindLiteral(MethodBase method, IReadOnlyList<ILInstruction> instructions, int index)
        {
            for (var i = index - 1; i >= 0 && i >= index - 6; i--)
            {
                if (instructions[i].OpCode == OpCodes.Newobj) return null;
                if (instructions[i].OpCode == OpCodes.Ldstr) return ILReader.ResolveString(method, instructions[i]);
            }
            return null;
        }

        // the field the new list is stored in right away (stfld, possibly after a dup)
        private static FieldInfo FindStoredField(MethodBase method, IReadOnlyList<ILInstruction> instructions,
            int index)
        {
            for (var i = index + 1; i < instructions.Count && i <= index + 2; i++)
            {
                if (instructions[i].OpCode == OpCodes.Stfld) return ILReader.ResolveField(method, instructions[i]);
                if (instructions[i].OpCode != OpCodes.Dup) return null;
            }
            return null;
        }

        private void CheckOneFieldPerProperty(ConventionContext context, Type type)
        {
            foreach (var group in type.GetFieldsInHierarchy(DomainTypes.IsFrameworkType)
                .Select(f => (Field: f, Attribute: f.GetCustomAttribute<ChildFieldAttribute>()))
                .Where(f => null != f.Attribute)
                .GroupBy(f => f.Attribute.PropertyName, StringComparer.Ordinal)
                .Where(g => g.Count() > 1 && g.Any(f => f.Field.DeclaringType == type)))
            {
                context.Report(this, type, string.Empty, $"has more than one field marked [ChildField(\"{group.Key}\")] " +
                    $"({string.Join(", ", group.Select(f => f.Field.Name))}): a property has one child field");
            }
        }
    }
}
