using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Reflection;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Creates the samples of the round-trip rules (<see cref="CarmaRules.DtoRoundTrip"/>,
    /// <see cref="CarmaRules.ReadOnlyRoundTrip"/>): each value distinct from the ones created before, so that a value
    /// that lands in the wrong place shows. A registered factory (<see cref="ConventionOptions.Samples"/>) comes first.
    /// </summary>
    internal sealed class SampleValues
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>
        /// How deep samples nest: a deeper one is not created (a recursive type).
        /// </summary>
        public const int MaxDepth = 6;

        private readonly ConventionSamples _samples;
        private readonly SampleContext _domainContext;
        private int _counter;


        public SampleValues(ConventionSamples samples, SampleContext domainContext)
        {
            _samples = samples ?? throw new ArgumentNullException(nameof(samples));
            _domainContext = domainContext ?? throw new ArgumentNullException(nameof(domainContext));
        }


        /// <summary>
        /// Gets the next number of the samples' sequence.
        /// </summary>
        public int Next() => ++_counter;

        /// <summary>
        /// Gets the properties of a DTO that it carries: public, readable and publicly settable.
        /// </summary>
        public static IEnumerable<PropertyInfo> GetDtoProperties(Type dto)
            => dto.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.CanRead && p.CanWrite && null != p.GetSetMethod() && p.GetIndexParameters().Length < 1);


        #region Samples of domain objects

        /// <summary>
        /// Creates a sample of a domain object: a registered factory's, else one built by its constructor taking an
        /// IDomainContext, with every stored field filled (child lists with one live and, for entities, one deleted
        /// child).
        /// </summary>
        public object CreateDomainObject(Type type, int depth)
        {
            if (depth > MaxDepth) throw new CannotSampleException($"{type.Name} nests too deep");

            if (!_samples.TryCreate(type, _domainContext, out var result))
            {
                var constructor = type.GetConstructors(AnyInstance)
                    .Where(c =>
                    {
                        var parameters = c.GetParameters();
                        return parameters.Length > 0 && parameters[0].ParameterType == typeof(IDomainContext)
                            && parameters.Skip(1).All(p => p.IsOptional);
                    })
                    .OrderBy(c => c.GetParameters().Length)
                    .FirstOrDefault();
                if (null == constructor) throw new CannotSampleException($"no sample of {type.Name} can be " +
                    "created (it has no constructor taking an IDomainContext only): give a sample factory " +
                    "(ConventionOptions.Samples), or excuse the type");

                var arguments = constructor.GetParameters().Select(p => Type.Missing).ToArray();
                arguments[0] = _domainContext;
                result = constructor.Invoke(BindingFlags.OptionalParamBinding, null, arguments, null);
            }

            Fill(result, depth);
            return result;
        }

        private void Fill(object domainObject, int depth)
        {
            var type = domainObject.GetType();
            foreach (var field in type.GetStoredFields())
            {
                var current = field.GetValue(domainObject);

                if (field.FieldType.IsChildList())
                {
                    var list = current ?? CreateList(field.FieldType, domainObject, field);
                    FillList(list, depth);
                    if (null == current) field.SetValue(domainObject, list);
                }
                else if (field.FieldType.IsDomainObject())
                {
                    if (null == current) field.SetValue(domainObject, CreateDomainObject(field.FieldType, depth + 1));
                    else Fill(current, depth + 1);
                }
                else
                {
                    field.SetValue(domainObject, CreateValue(field.FieldType, field.Name, depth + 1));
                }
            }

            Invoke(domainObject, "RegisterCurrentChildValues");
        }

        private object CreateList(Type listType, object parent, FieldInfo field)
        {
            var withParent = listType.GetConstructor(AnyInstance, null,
                new[] { typeof(IDomainObject), typeof(string), typeof(IDomainContext) }, null);
            if (null != withParent) return withParent.Invoke(new[] { parent, (object)field.Name, _domainContext });

            var plain = listType.GetConstructor(AnyInstance, null, new[] { typeof(IDomainContext) }, null);
            if (null != plain) return plain.Invoke(new object[] { _domainContext });

            throw new CannotSampleException($"child list {field.Name} is null, and no {listType.Name} can be " +
                "created: create it in the constructor, or give a sample factory (ConventionOptions.Samples)");
        }

        // one live child (new) and, for entities, one deleted (stored) child
        private void FillList(object list, int depth)
        {
            var childType = list.GetType().GetChildListItemType();
            ((IList)list).Add(CreateDomainObject(childType, depth + 1));

            if (!typeof(IPersisted).IsAssignableFrom(childType)) return;

            var deleted = CreateDomainObject(childType, depth + 1);
            MarkOld(deleted, "deleted" + Next());
            var restore = list.GetType().GetMethod(nameof(DomainBindingList<ITrackState>.RestoreDeleted));
            var array = Array.CreateInstance(childType, 1);
            array.SetValue(deleted, 0);
            restore?.Invoke(list, new object[] { array });
        }

        /// <summary>
        /// Marks a sample entity stored, with the identity key given.
        /// </summary>
        public void MarkOld(object entity, string key)
        {
            var argument = entity.GetType().GetDomainEntityArgument();
            if (null == argument) return;

            var entityType = typeof(DomainEntity<>).MakeGenericType(argument);
            var identityType = typeof(DomainEntityIdentity<>).MakeGenericType(argument);
            var identity = Activator.CreateInstance(identityType, key);
            var markOld = entityType.GetMethod("MarkOld", AnyInstance, null, new[] { identityType }, null);
            markOld?.Invoke(entity, new[] { identity });
        }

        #endregion

        #region Samples of values

        /// <summary>
        /// Creates a sample value of a type, distinct from the samples created before (by this instance).
        /// </summary>
        /// <param name="type">the type of the value</param>
        /// <param name="name">the name of the field, property or parameter, used in a string sample</param>
        /// <param name="depth">the depth of nesting, to stop a recursion</param>
        /// <param name="where">where the value goes, for a message</param>
        public object CreateValue(Type type, string name, int depth, string where = null)
        {
            if (depth > MaxDepth) throw new CannotSampleException($"{type.Name} nests too deep");
            if (_samples.TryCreate(type, _domainContext, out var sample)) return sample;

            var n = Next();
            var underlying = Nullable.GetUnderlyingType(type);
            if (null != underlying) return CreateValue(underlying, name, depth, where);

            if (type == typeof(string)) return $"s_{Clean(name)}_{n}";
            if (type == typeof(bool)) return true;
            if (type == typeof(char)) return (char)('a' + n % 26);
            if (type == typeof(decimal)) return n + 0.25m;
            if (type == typeof(double)) return n + 0.5d;
            if (type == typeof(float)) return n + 0.5f;
            if (type.IsPrimitive) return Convert.ChangeType(n % 100 + 1, type);
            if (type == typeof(DateTime)) return new DateTime(2001, 2, 3, 4, 5, 6, DateTimeKind.Utc).AddDays(n);
            if (type == typeof(DateTimeOffset))
                return new DateTimeOffset(2001, 2, 3, 4, 5, 6, TimeSpan.Zero).AddDays(n);
            if (type == typeof(TimeSpan)) return TimeSpan.FromMinutes(n);
            if (type == typeof(Guid)) return new Guid(n, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10);
            if (type.IsEnum)
            {
                // the values cycle, so that two of the same enum differ (zero only if it is the only value)
                var info = type.GetEnumInfo();
                var values = info.Values.Where(v => info.ToRaw(v) != 0).ToList();
                if (values.Count < 1) values = info.Values.ToList();
                if (values.Count < 1) throw new CannotSampleException($"enum {type.Name} has no values");
                return values[n % values.Count];
            }
            if (type == typeof(byte[])) return new byte[] { 1, 2, (byte)(n % 256) };
            if (type == typeof(Uri)) return new Uri($"https://example.com/s_{Clean(name)}_{n}");
            if (type == typeof(FileContent)) return new FileContent(new MemoryStream(new byte[] { 3, 4, (byte)(n % 256) }),
                "text/plain", $"s_{Clean(name)}_{n}.txt");
            if (typeof(Stream).IsAssignableFrom(type) && type.IsAssignableFrom(typeof(MemoryStream)))
                return new MemoryStream(new byte[] { 5, 6, (byte)(n % 256) });
            if (type.IsGenericTypeOf(typeof(DomainEntityIdentity<>)))
                return Activator.CreateInstance(type, $"id_{Clean(name)}_{n}");
            if (type.IsDto()) return CreateDto(type, depth + 1);
            if (type.IsDomainObject()) return CreateDomainObject(type, depth + 1);

            if (type.IsArray && type.GetArrayRank() == 1)
            {
                var array = Array.CreateInstance(type.GetElementType(), 1);
                array.SetValue(CreateValue(type.GetElementType(), name, depth + 1), 0);
                return array;
            }

            var collection = CreateCollection(type, name, depth);
            if (null != collection) return collection;

            return CreateObject(type, name, depth, where ?? $"field {name}");
        }

        private object CreateCollection(Type type, string name, int depth)
        {
            var element = type.GetCollectionElementType();
            if (null == element) return null;

            var immutable = CreateImmutableCollection(type, element, name, depth);
            if (null != immutable) return immutable;

            var listType = type.IsInterface || type.IsAbstract ? typeof(List<>).MakeGenericType(element) : type;
            if (!type.IsAssignableFrom(listType) || null == listType.GetConstructor(Type.EmptyTypes)) return null;

            var result = Activator.CreateInstance(listType);
            var add = listType.GetMethod("Add", new[] { element });
            if (null == add) return null;
            add.Invoke(result, new[] { CreateValue(element, name, depth + 1) });
            return result;
        }

        /// <summary>
        /// Creates a sample object: by its [SerializationConstructor], else its only public constructor (each argument a
        /// sample), else a public parameterless one with every public settable property set.
        /// </summary>
        public object CreateObject(Type type, string name, int depth, string where)
        {
            if (type.IsInterface || type.IsAbstract)
                throw new CannotSampleException($"no sample of {type.Name} ({where}) can be created: it is " +
                    "an interface or abstract");

            var constructors = type.GetConstructors(AnyInstance);
            var chosen = constructors.FirstOrDefault(c => c.IsDefined(typeof(SerializationConstructorAttribute), false))
                ?? (type.GetConstructors().Length == 1 && type.GetConstructors()[0].GetParameters().Length > 0
                    ? type.GetConstructors()[0] : null);

            try
            {
                if (null != chosen) return chosen.Invoke(chosen.GetParameters()
                    .Select(p => CreateValue(p.ParameterType, p.Name, depth + 1,
                        $"parameter {p.Name} of the constructor of {type.Name}, for {where}")).ToArray());

                var plain = type.GetConstructor(Type.EmptyTypes);
                if (null == plain && !type.IsValueType) throw new CannotSampleException(
                    $"no sample of {type.Name} ({where}) can be created: it has no usable constructor");

                var result = null == plain ? Activator.CreateInstance(type) : plain.Invoke(null);
                foreach (var property in type.GetProperties().Where(p => p.CanWrite && null != p.GetSetMethod()
                    && p.GetIndexParameters().Length < 1))
                    property.SetValue(result, CreateValue(property.PropertyType, property.Name, depth + 1,
                        $"property {property.Name} of {type.Name}, for {where}"));
                return result;
            }
            catch (TargetInvocationException ex)
            {
                throw new CannotSampleException($"no sample of {type.Name} ({where}) can be created: its " +
                    $"constructor threw {ex.InnerException?.GetType().Name}: {ex.InnerException?.Message}");
            }
        }

        /// <summary>
        /// Creates a sample DTO: every public settable property set; a DTO of an entity describes a stored one (an
        /// identity, no preset identity).
        /// </summary>
        public object CreateDto(Type type, int depth)
        {
            if (depth > MaxDepth) throw new CannotSampleException($"{type.Name} nests too deep");
            if (_samples.TryCreate(type, _domainContext, out var sample)) return sample;

            var constructor = type.GetConstructor(Type.EmptyTypes) ?? throw new CannotSampleException(
                $"no sample of DTO {type.Name} can be created: it has no public parameterless constructor");
            var result = constructor.Invoke(null);

            foreach (var property in GetDtoProperties(type))
            {
                if (property.Name == nameof(IDomainEntityDto<object>.PresetId)
                    && property.PropertyType.IsGenericTypeOf(typeof(DomainEntityIdentity<>))) continue;
                property.SetValue(result, CreateValue(property.PropertyType, property.Name, depth + 1));
            }
            return result;
        }

        #endregion

        // an immutable collection (System.Collections.Immutable) of one item: built by its factory's CreateRange
        private object CreateImmutableCollection(Type type, Type element, string name, int depth)
        {
            if (!type.IsGenericType || type.GetGenericArguments().Length != 1) return null;

            var definition = type.GetGenericTypeDefinition();
            if (definition.Namespace != "System.Collections.Immutable") return null;

            var factoryName = definition.Name.Substring(0, definition.Name.IndexOf('`'));
            if (definition.IsInterface && factoryName.StartsWith("I")) factoryName = factoryName.Substring(1);

            var createRange = definition.Assembly.GetType("System.Collections.Immutable." + factoryName)
                ?.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == "CreateRange" && m.IsGenericMethodDefinition
                    && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1);
            if (null == createRange) return null;

            var items = Array.CreateInstance(element, 1);
            items.SetValue(CreateValue(element, name, depth + 1), 0);
            var result = createRange.MakeGenericMethod(element).Invoke(null, new object[] { items });

            return type.IsInstanceOfType(result) ? result : null;
        }

        private static string Clean(string name) => new string((name ?? string.Empty)
            .Where(char.IsLetterOrDigit).ToArray());

        private static void Invoke(object target, string name)
        {
            for (var type = target.GetType(); null != type; type = type.BaseType)
            {
                var method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic
                    | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                if (null == method) continue;
                method.Invoke(target, null);
                return;
            }
        }
    }
}
