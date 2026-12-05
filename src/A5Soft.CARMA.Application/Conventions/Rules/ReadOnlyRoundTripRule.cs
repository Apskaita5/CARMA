using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using A5Soft.CARMA.Application.DataPortal.Internal;
using A5Soft.CARMA.Application.DataPortal.Protocol;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Reflection;
using Newtonsoft.Json;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// Checks on samples that a lookup or a query result comes back from a JSON string as it was sent
    /// (<see cref="CarmaRules.ReadOnlyRoundTrip"/>).
    /// </summary>
    internal sealed class ReadOnlyRoundTripRule : ApplicationConventionRule
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly System.Collections.Generic.IReadOnlyDictionary<string, Type> NoTypes
            = new System.Collections.Generic.Dictionary<string, Type>();

        public override string Name => CarmaRules.ReadOnlyRoundTrip;

        protected override void Check(ApplicationConventionContext context)
        {
            var framework = typeof(QueryResultBase).Assembly;
            SampleContext domainContext = null;

            foreach (var type in context.Types.Where(t => t.IsClass && !t.IsAbstract && !t.ContainsGenericParameters
                && t.Assembly != framework && (t.IsLookup() || t.IsQueryResult())))
            {
                // its own private serialization constructor: a repository's derived class has none, and a type with a
                // missing or public one is reported by ReadOnlyShape
                var constructors = type.GetConstructors(AnyInstance)
                    .Where(c => c.IsDefined(typeof(SerializationConstructorAttribute), false)).ToList();
                if (constructors.Count != 1 || !constructors[0].IsPrivate) continue;

                if (null == domainContext) domainContext = new SampleContext(context.Metadata);
                Check(context, type, constructors[0], new SampleValues(context.Options.Samples, domainContext));
            }
        }


        private void Check(ApplicationConventionContext context, Type type, ConstructorInfo constructor,
            SampleValues samples)
        {
            object sent;
            try
            {
                // a registered factory builds the whole sample: its constructor arguments are unknown
                if (context.Options.Samples.Has(type)) sent = samples.CreateValue(type, type.Name, 0, type.Name);
                else if (!CheckConstructor(context, type, constructor, samples, out sent)) return;
            }
            catch (CannotSampleException ex)
            {
                Warn(context, type, $"not round-trip tested: {ex.Message}");
                return;
            }
            catch (Exception ex)
            {
                Warn(context, type, $"not round-trip tested: creating a sample threw {Describe(ex)}");
                return;
            }

            string json;
            object received;
            try
            {
                json = Write(sent, type);
                received = Read(json, type);
            }
            catch (Exception ex)
            {
                context.Report(this, type, null, string.Empty, "cannot make the round trip to and from a JSON string " +
                    $"(as a data portal response): it threw {Describe(ex)}");
                return;
            }

            if (null == received || received.GetType() != type)
            {
                context.Report(this, type, null, string.Empty, $"comes back from a JSON string as " +
                    $"{received?.GetType().Name ?? "null"}, not {type.Name}");
                return;
            }

            if (Write(received, type) == json) return;

            var reported = false;
            foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(p => p.GetIndexParameters().Length < 1 && null != p.GetGetMethod(false)))
            {
                string expected, actual;
                try
                {
                    expected = Write(property.GetValue(sent), property.PropertyType);
                    actual = Write(property.GetValue(received), property.PropertyType);
                }
                catch (Exception ex)
                {
                    context.Report(this, type, property, property.Name, $"cannot be compared after the round trip: " +
                        $"reading or writing it threw {Describe(ex)}");
                    reported = true;
                    continue;
                }

                if (expected == actual) continue;

                context.Report(this, type, property, property.Name, $"changes in the round trip to and from a JSON " +
                    $"string (sent {Shorten(expected)}, got {Shorten(actual)})");
                reported = true;
            }

            if (!reported) context.Report(this, type, null, string.Empty, "changes in the round trip to and from a " +
                $"JSON string (sent {Shorten(json)}, got {Shorten(Write(received, type))})");
        }

        // each property of a parameter's name and type holds what the parameter was given: one the constructor does not
        // assign (or assigns another parameter to) would be at its default, or wrong, on both sides of the wire
        private bool CheckConstructor(ApplicationConventionContext context, Type type, ConstructorInfo constructor,
            SampleValues samples, out object sent)
        {
            var parameters = constructor.GetParameters();
            var arguments = parameters.Select(p => samples.CreateValue(p.ParameterType, p.Name, 1,
                $"parameter {p.Name} of the serialization constructor of {type.Name}")).ToArray();

            try
            {
                sent = constructor.Invoke(arguments);
            }
            catch (TargetInvocationException ex)
            {
                Warn(context, type, $"not round-trip tested: its serialization constructor threw {Describe(ex)} with " +
                    "the samples: give a sample factory (ConventionOptions.Samples), or excuse the type");
                sent = null;
                return false;
            }

            var reported = false;
            for (var i = 0; i < parameters.Length; i++)
            {
                var parameter = parameters[i];
                var property = type.GetProperties(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault(p =>
                    p.GetIndexParameters().Length < 1 && null != p.GetGetMethod(false)
                    && p.PropertyType == parameter.ParameterType
                    && string.Equals(p.Name, parameter.Name, StringComparison.OrdinalIgnoreCase));
                if (null == property) continue; // refused by the data portal (and reported by ReadOnlyShape)

                var expected = Write(arguments[i], parameter.ParameterType);
                var actual = Write(property.GetValue(sent), property.PropertyType);
                if (expected == actual) continue;

                context.Report(this, type, property, property.Name, $"is not set to its serialization constructor " +
                    $"parameter {parameter.Name} (passed {Shorten(expected)}, holds {Shorten(actual)}): the constructor " +
                    "does not assign it, or assigns another parameter to it");
                reported = true;
            }

            // a wrong assignment would show again in the round trip
            return !reported;
        }

        private void Warn(ApplicationConventionContext context, Type type, string message)
            => context.Report(this, type, null, string.Empty, message, ConventionSeverity.Warning);


        // as the server writes a response: by the declared type, files as null
        private static string Write(object value, Type type)
        {
            var serializer = DataPortalSerialization.CreateSerializer(DataPortalSerialization.PortalMessageMaxDepth);
            serializer.Context = new StreamingContext(StreamingContextStates.Remoting, new ResponseFiles(NoTypes));
            using (var writer = new StringWriter())
            {
                serializer.Serialize(writer, value, type);
                return writer.ToString();
            }
        }

        // as the client reads a response
        private static object Read(string json, Type type)
        {
            var serializer = DataPortalSerialization.CreateSerializer(DataPortalSerialization.PortalMessageMaxDepth);
            serializer.Context = new StreamingContext(StreamingContextStates.Remoting, new NoFiles(NoTypes));
            using (var reader = new JsonTextReader(new StringReader(json)) { MaxDepth = DataPortalSerialization.PortalMessageMaxDepth })
                return serializer.Deserialize(reader, type);
        }

        private static string Describe(Exception ex)
        {
            var inner = ex is TargetInvocationException && null != ex.InnerException ? ex.InnerException : ex;
            return $"{inner.GetType().Name}: {inner.Message}";
        }

        private static string Shorten(string value)
            => null == value ? "null" : value.Length > 60 ? value.Substring(0, 57) + "..." : value;
    }
}
