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
using Newtonsoft.Json.Linq;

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
            // the types named on the wire (System.Type values): none, a DTO holds no Type
            private static readonly IReadOnlyDictionary<string, Type> NoTypes = new Dictionary<string, Type>();

            private readonly DtoRoundTripRule _rule;
            private readonly ApplicationConventionContext _context;
            private readonly SampleContext _domainContext;
            private readonly JsonSerializerSettings _settings;
            private readonly Type _type;
            private readonly Type _dto;
            private readonly SampleValues _values;


            public RoundTrip(DtoRoundTripRule rule, ApplicationConventionContext context, SampleContext domainContext,
                JsonSerializerSettings settings, Type type, Type dto)
            {
                _rule = rule;
                _context = context;
                _domainContext = domainContext;
                _settings = settings;
                _type = type;
                _values = new SampleValues(context.Options.Samples, domainContext);
                _dto = dto;
            }


            public void Run()
            {
                object original;
                object rebuilt;
                try
                {
                    original = _values.CreateDomainObject(_type, 0);
                    // a stored root: its identity travels too
                    if (original is IPersisted) _values.MarkOld(original, "root" + _values.Next());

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
                    sample = _values.CreateDto(_dto, 0);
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

                foreach (var property in SampleValues.GetDtoProperties(_dto))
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

            #region Comparison

            private void CompareObjects(object expected, object actual, string path, int depth)
            {
                if (depth > SampleValues.MaxDepth) return;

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

            private object ToDto(object domainObject)
            {
                var method = domainObject.GetType().GetMethod("ToDto", BindingFlags.Instance | BindingFlags.Public,
                    null, Type.EmptyTypes, null) ?? throw new CannotSampleException(
                    $"{domainObject.GetType().Name} has no public ToDto method");
                return method.Invoke(domainObject, null);
            }

            private static IList<object> GetDeleted(object list)
                => ((IEnumerable)list.GetType().GetProperty(nameof(DomainBindingList<ITrackState>.DeletedList))
                    ?.GetValue(list) ?? Array.Empty<object>()).Cast<object>().ToList();

            #endregion
        }

    }
}