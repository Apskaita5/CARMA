using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using A5Soft.CARMA.Application.DataPortal.Internal;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Reflection;
using A5Soft.CARMA.Domain.Rules;
using Newtonsoft.Json;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Checks on samples that no data is lost between a domain object and its DTO (<see cref="CarmaRules.DtoRoundTrip"/>).
    /// </summary>
    internal sealed class DtoRoundTripRule : ApplicationConventionRule
    {
        public override string Name => CarmaRules.DtoRoundTrip;

        protected override void Check(ApplicationConventionContext context)
        {
            JsonSerializerSettings settings = null;
            SampleContext domainContext = null;

            foreach (var type in context.Types.Where(t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters))
            {
                var dto = type.GetDtoType();
                if (null == dto || dto.IsAbstract || dto.ContainsGenericParameters) continue;

                if (null == settings)
                {
                    settings = DataPortalSerialization.GetSerializerSettings(DataPortalSerialization.PortalMessageMaxDepth);
                    domainContext = new SampleContext(context.Metadata);
                }

                var roundTrip = new RoundTrip(this, context, domainContext, settings, type, dto);
                try
                {
                    roundTrip.Run();
                }
                catch (Exception ex)    // a type's failure ends its own check only
                {
                    var inner = ex is TargetInvocationException && null != ex.InnerException ? ex.InnerException : ex;
                    roundTrip.Warn($"not round-trip tested: the check threw {inner.GetType().Name}: {inner.Message}");
                }
            }
        }


        /// <summary>
        /// One domain type's round trips.
        /// </summary>
        private sealed class RoundTrip
        {
            private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            private const int MaxDepth = 6;
            // the types named on the wire (System.Type values): none, a DTO holds no Type
            private static readonly IReadOnlyDictionary<string, Type> NoTypes = new Dictionary<string, Type>();

            private readonly DtoRoundTripRule _rule;
            private readonly ApplicationConventionContext _context;
            private readonly SampleContext _domainContext;
            private readonly JsonSerializerSettings _settings;
            private readonly Type _type;
            private readonly Type _dto;
            private int _counter;


            public RoundTrip(DtoRoundTripRule rule, ApplicationConventionContext context, SampleContext domainContext,
                JsonSerializerSettings settings, Type type, Type dto)
            {
                _rule = rule;
                _context = context;
                _domainContext = domainContext;
                _settings = settings;
                _type = type;
                _dto = dto;
            }


            public void Run()
            {
                object original;
                object rebuilt;
                try
                {
                    original = CreateDomainObject(_type, 0);
                    // a stored root: its identity travels too
                    if (original is IPersisted) MarkOld(original, "root" + Next());

                    var dto = ToDto(original);
                    var received = SendUpstream(dto);
                    rebuilt = ((IDomainObjectDto)received).ToEntity(_domainContext);
                }
                catch (CannotSampleException ex)
                {
                    Warn($"not round-trip tested: {ex.Message}");
                    return;
                }
                catch (Exception ex)
                {
                    var inner = ex is TargetInvocationException && null != ex.InnerException ? ex.InnerException : ex;
                    Warn($"not round-trip tested: the round trip domain object → DTO → domain object threw " +
                        $"{inner.GetType().Name}: {inner.Message}");
                    return;
                }

                if (null == rebuilt || rebuilt.GetType() != _type)
                {
                    Fail(string.Empty, $"the DTO's ToEntity returns {rebuilt?.GetType().Name ?? "null"}, not {_type.Name}");
                    return;
                }

                CompareObjects(original, rebuilt, _type.Name, 0);
                RunReverse();
            }

            // DTO -> domain object -> DTO: every DTO property comes back
            private void RunReverse()
            {
                object sample;
                object back;
                try
                {
                    sample = CreateDto(_dto, 0);
                    var entity = ((IDomainObjectDto)sample).ToEntity(_domainContext);
                    back = ToDto(entity);
                }
                catch (CannotSampleException ex)
                {
                    Warn($"not round-trip tested from its DTO: {ex.Message}");
                    return;
                }
                catch (Exception ex)
                {
                    var inner = ex is TargetInvocationException && null != ex.InnerException ? ex.InnerException : ex;
                    Warn($"not round-trip tested from its DTO: the round trip DTO → domain object → DTO threw " +
                        $"{inner.GetType().Name}: {inner.Message}");
                    return;
                }

                foreach (var property in GetDtoProperties(_dto))
                {
                    var sent = property.GetValue(sample);
                    var got = property.GetValue(back);
                    if (Same(sent, got)) continue;
                    var expected = Serialize(sent);
                    var actual = Serialize(got);
                    Fail($"{DtoName}.{property.Name}", $"DTO property {DtoName}." +
                        $"{property.Name} is lost in the round trip DTO → domain object → DTO (sent {Shorten(expected)}, " +
                        $"got {Shorten(actual)}): the domain object does not read it, or ToDto does not write it");
                }
            }

            #region Samples of domain objects

            private object CreateDomainObject(Type type, int depth)
            {
                if (depth > MaxDepth) throw new CannotSampleException($"{type.Name} nests too deep");

                if (!_context.Options.Samples.TryCreate(type, _domainContext, out var result))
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

            private void MarkOld(object entity, string key)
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

            private object CreateValue(Type type, string name, int depth, string where = null)
            {
                if (depth > MaxDepth) throw new CannotSampleException($"{type.Name} nests too deep");
                if (_context.Options.Samples.TryCreate(type, _domainContext, out var sample)) return sample;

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
                    var info = type.GetEnumInfo();
                    return info.Values.FirstOrDefault(v => info.ToRaw(v) != 0) ?? info.Values.FirstOrDefault()
                        ?? throw new CannotSampleException($"enum {type.Name} has no values");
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

                var listType = type.IsInterface || type.IsAbstract ? typeof(List<>).MakeGenericType(element) : type;
                if (!type.IsAssignableFrom(listType) || null == listType.GetConstructor(Type.EmptyTypes)) return null;

                var result = Activator.CreateInstance(listType);
                var add = listType.GetMethod("Add", new[] { element });
                if (null == add) return null;
                add.Invoke(result, new[] { CreateValue(element, name, depth + 1) });
                return result;
            }

            // a class or struct: its [SerializationConstructor], else its only public constructor (each argument a
            // sample), else a public parameterless one with every public settable property set
            private object CreateObject(Type type, string name, int depth, string where)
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

            // a DTO: every public settable property set; a DTO of an entity describes a stored one (an identity, no
            // preset identity)
            private object CreateDto(Type type, int depth)
            {
                if (depth > MaxDepth) throw new CannotSampleException($"{type.Name} nests too deep");
                if (_context.Options.Samples.TryCreate(type, _domainContext, out var sample)) return sample;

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

            #region Comparison

            private void CompareObjects(object expected, object actual, string path, int depth)
            {
                if (depth > MaxDepth) return;

                // an entity's identity (and so whether it is stored)
                if (expected is IPersisted persisted && actual is IPersisted rebuilt)
                {
                    var idE = expected.GetType().GetProperty("Id")?.GetValue(expected);
                    var idA = actual.GetType().GetProperty("Id")?.GetValue(actual);
                    if (!Equals(idE, idA) || persisted.IsNew != rebuilt.IsNew) Lost(path + ".Id",
                        $"{Describe(idE)} ({(persisted.IsNew ? "new" : "stored")})",
                        $"{Describe(idA)} ({(rebuilt.IsNew ? "new" : "stored")})");
                }

                foreach (var field in expected.GetType().GetStoredFields())
                {
                    var fieldPath = $"{path}.{field.Name}";
                    var e = field.GetValue(expected);
                    var a = field.GetValue(actual);

                    if (null == e && null == a) continue;
                    if (null == e || null == a)
                    {
                        Lost(fieldPath, Describe(e), Describe(a));
                        continue;
                    }

                    if (field.FieldType.IsChildList()) CompareLists(e, a, fieldPath, depth);
                    else if (e.GetType().IsDomainObject()) CompareObjects(e, a, fieldPath, depth + 1);
                    else if (!ValuesEqual(e, a)) Lost(fieldPath, Describe(e), Describe(a));
                }
            }

            private void CompareLists(object expected, object actual, string path, int depth)
            {
                var e = ((IEnumerable)expected).Cast<object>().ToList();
                var a = ((IEnumerable)actual).Cast<object>().ToList();
                if (e.Count != a.Count) Lost(path, $"{e.Count} children", $"{a.Count}");
                for (var i = 0; i < System.Math.Min(e.Count, a.Count); i++)
                    CompareObjects(e[i], a[i], $"{path}[{i}]", depth + 1);

                var deletedExpected = GetDeleted(expected);
                var deletedActual = GetDeleted(actual);
                if (deletedExpected.Count != deletedActual.Count)
                {
                    Lost($"{path} (deleted)", $"{deletedExpected.Count} deleted children", $"{deletedActual.Count}");
                    return;
                }
                for (var i = 0; i < deletedExpected.Count; i++)
                {
                    var idE = deletedExpected[i].GetType().GetProperty("Id")?.GetValue(deletedExpected[i]);
                    var idA = deletedActual[i].GetType().GetProperty("Id")?.GetValue(deletedActual[i]);
                    if (!Equals(idE, idA)) Lost($"{path} (deleted)[{i}].Id", Describe(idE), Describe(idA));
                }
            }

            private bool ValuesEqual(object expected, object actual)
            {
                if (expected is FileContent file) return actual is FileContent other && FilesEqual(file, other);

                var type = expected.GetType();
                var lookup = type.FindGenericInterface(typeof(ILookup<>));
                if (null != lookup)
                {
                    var id = lookup.GetProperty("Id");
                    return Equals(id.GetValue(expected), id.GetValue(actual));
                }

                if (type.IsValueType || type == typeof(string) || OverridesEquals(type)) return Equals(expected, actual);

                return Serialize(expected) == Serialize(actual);
            }

            private static bool OverridesEquals(Type type)
                => type.GetMethod(nameof(Equals), new[] { typeof(object) })?.DeclaringType != typeof(object);

            #endregion

            #region Helpers

            private void Lost(string path, string expected, string actual)
                => Fail(path, $"{path} is lost in the round trip domain object → DTO → domain object (expected " +
                    $"{expected}, got {actual}): map it in the DTO (both constructors), or mark the field [NotStored] if " +
                    "it holds no stored state");

            private void Fail(string path, string message) => _context.Report(_rule, _type, null, path, message);

            public void Warn(string message)
                => _context.Report(_rule, _type, null, string.Empty, message, ConventionSeverity.Warning);

            private int Next() => ++_counter;

            private string DtoName => _dto.IsNested ? $"{_dto.DeclaringType?.Name}.{_dto.Name}" : _dto.Name;

            // as written in a request: a file becomes a reference, its content travels apart
            private string Serialize(object value)
            {
                var serializer = JsonSerializer.Create(_settings);
                serializer.Context = new StreamingContext(StreamingContextStates.Remoting, new OutgoingFiles(NoTypes));
                using (var writer = new StringWriter())
                {
                    serializer.Serialize(writer, value);
                    return writer.ToString();
                }
            }

            // a DTO sent as a request is: serialized with its files detached, and read back with them
            private object SendUpstream(object dto)
            {
                var outgoing = new OutgoingFiles(NoTypes);
                var writerSerializer = JsonSerializer.Create(_settings);
                writerSerializer.Context = new StreamingContext(StreamingContextStates.Remoting, outgoing);
                string json;
                using (var writer = new StringWriter())
                {
                    writerSerializer.Serialize(writer, dto, _dto);
                    json = writer.ToString();
                }

                var readerSerializer = JsonSerializer.Create(_settings);
                readerSerializer.Context = new StreamingContext(StreamingContextStates.Remoting,
                    new IncomingFiles(outgoing.Files, NoTypes));
                using (var reader = new StringReader(json))
                    return readerSerializer.Deserialize(reader, _dto);
            }

            private bool Same(object expected, object actual)
            {
                if (null == expected || null == actual) return null == expected && null == actual;
                if (expected is FileContent file) return actual is FileContent other && FilesEqual(file, other);
                return Serialize(expected) == Serialize(actual);
            }

            // the same file: the same name, type and content
            private static bool FilesEqual(FileContent expected, FileContent actual)
            {
                if (ReferenceEquals(expected, actual)) return true;
                return expected.FileName == actual.FileName && expected.ContentType == actual.ContentType
                    && ReadAll(expected.Content).SequenceEqual(ReadAll(actual.Content));
            }

            private static byte[] ReadAll(Stream stream)
            {
                if (null == stream || !stream.CanSeek) return Array.Empty<byte>();
                var position = stream.Position;
                try
                {
                    stream.Position = 0;
                    using (var copy = new MemoryStream())
                    {
                        stream.CopyTo(copy);
                        return copy.ToArray();
                    }
                }
                finally
                {
                    stream.Position = position;
                }
            }

            private static string Describe(object value) => null == value ? "null" : Shorten(value.ToString());

            private static string Shorten(string value)
                => null == value ? "null" : value.Length > 60 ? value.Substring(0, 57) + "..." : value;

            private static string Clean(string name) => new string((name ?? string.Empty)
                .Where(char.IsLetterOrDigit).ToArray());

            private object ToDto(object domainObject)
            {
                var method = domainObject.GetType().GetMethod("ToDto", BindingFlags.Instance | BindingFlags.Public,
                    null, Type.EmptyTypes, null) ?? throw new CannotSampleException(
                    $"{domainObject.GetType().Name} has no public ToDto method");
                return method.Invoke(domainObject, null);
            }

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

            private static IEnumerable<PropertyInfo> GetDtoProperties(Type dto)
                => dto.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .Where(p => p.CanRead && p.CanWrite && null != p.GetSetMethod() && p.GetIndexParameters().Length < 1);

            private static IList<object> GetDeleted(object list)
                => ((IEnumerable)list.GetType().GetProperty(nameof(DomainBindingList<ITrackState>.DeletedList))
                    ?.GetValue(list) ?? Array.Empty<object>()).Cast<object>().ToList();

            #endregion
        }

        /// <summary>
        /// No sample of a type can be created.
        /// </summary>
        private sealed class CannotSampleException : Exception
        {
            private const string FieldRemedy = ": give a sample factory (ConventionOptions.Samples), mark the field " +
                "[NotStored] if it holds no stored state, or excuse the type";

            public CannotSampleException(string message)
                : base(message.Contains("(ConventionOptions.Samples)") || message.Contains("nests too deep")
                    ? message : message + FieldRemedy)
            { }
        }

        /// <summary>
        /// The domain context of the samples: the app's metadata, no validation rules (the samples are not valid data,
        /// and are never checked).
        /// </summary>
        private sealed class SampleContext : IDomainContext, IValidationEngineProvider
        {
            public SampleContext(IMetadataProvider metadata)
            {
                MetadataProvider = metadata ?? throw new ArgumentNullException(nameof(metadata));
            }

            public IMetadataProvider MetadataProvider { get; }

            public IValidationEngineProvider ValidationProvider => this;

            public BindingMode BindingMode => BindingMode.WinForms;

            public IValidationEngine GetValidationEngine(Type entityType)
                => new NoRulesEngine(MetadataProvider.GetEntityMetadata(entityType));

            public IValidationEngine GetValidationEngine<T>() where T : class => GetValidationEngine(typeof(T));
        }

        private sealed class NoRulesEngine : IValidationEngine
        {
            private static readonly IReadOnlyCollection<BrokenRule> None = Array.Empty<BrokenRule>();

            public NoRulesEngine(IEntityMetadata metadata)
            {
                EntityMetadata = metadata;
            }

            public IEntityMetadata EntityMetadata { get; }

            public IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance, string propName) => None;

            public IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance, string propName,
                bool includeDependentProps) => None;

            public IReadOnlyCollection<BrokenRule> GetBrokenRules(object instance) => None;

            public IReadOnlyCollection<BrokenRule> GetAllBrokenRules(object instance) => None;

            public HashSet<string> GetDependentPropertyNames(string propName) => new HashSet<string>();

            public IPropertyConstraints GetPropertyConstraints(string propName) => null;

            public IPropertyConstraints GetPropertyConstraints(object instance, string propName) => null;
        }
    }
}