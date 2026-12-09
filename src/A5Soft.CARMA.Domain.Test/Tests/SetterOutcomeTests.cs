using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    // every value setter overload, for the same four outcomes: a change, the same value (as stored), a locked property
    // and suspended validation; a new overload without a row fails EveryValueSetterOverload_HasARow
    public class SetterOutcomeTests
    {
        private static readonly Guid G1 = new Guid("11111111-1111-1111-1111-111111111111");

        // property, a first value, a value equal to it as stored (another instance where it is a class), another value
        public static IEnumerable<object[]> Rows()
        {
            var context = new DomainTestContext();
            var resource = new Disposable();
            // stored (clean) lines: a new one is dirty, and so would be its parent
            var kid = TestData.StoredLine(context, "k1");
            var moment = new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.FromHours(2));

            return new List<object[]>
            {
                new object[] { nameof(EverySetter.Text), "a", " a ", "b" },
                new object[] { nameof(EverySetter.SingleLine), "Ann Lee", " Ann\u00A0\u00A0Lee\u200B ", "Bob" },
                new object[] { nameof(EverySetter.MultiLine), "a\r\nb", "a\nb  \n", "c" },
                new object[] { nameof(EverySetter.Char), 'a', 'a', 'b' },
                new object[] { nameof(EverySetter.CharN), (char?)'a', (char?)'a', null },
                new object[] { nameof(EverySetter.Guid), G1, G1, Guid.Empty },
                new object[] { nameof(EverySetter.GuidN), (Guid?)G1, (Guid?)G1, null },
                new object[] { nameof(EverySetter.Int), 5, 5, 7 },
                new object[] { nameof(EverySetter.IntN), (int?)5, (int?)5, null },
                new object[] { nameof(EverySetter.UInt), 5u, 5u, 7u },
                new object[] { nameof(EverySetter.UIntN), (uint?)5u, (uint?)5u, null },
                new object[] { nameof(EverySetter.Short), (short)5, (short)5, (short)7 },
                new object[] { nameof(EverySetter.ShortN), (short?)5, (short?)5, null },
                new object[] { nameof(EverySetter.UShort), (ushort)5, (ushort)5, (ushort)7 },
                new object[] { nameof(EverySetter.UShortN), (ushort?)5, (ushort?)5, null },
                new object[] { nameof(EverySetter.Byte), (byte)5, (byte)5, (byte)7 },
                new object[] { nameof(EverySetter.ByteN), (byte?)5, (byte?)5, null },
                new object[] { nameof(EverySetter.SByte), (sbyte)5, (sbyte)5, (sbyte)-7 },
                new object[] { nameof(EverySetter.SByteN), (sbyte?)5, (sbyte?)5, null },
                new object[] { nameof(EverySetter.Long), 5L, 5L, 7L },
                new object[] { nameof(EverySetter.LongN), (long?)5L, (long?)5L, null },
                new object[] { nameof(EverySetter.ULong), 5UL, 5UL, 7UL },
                new object[] { nameof(EverySetter.ULongN), (ulong?)5UL, (ulong?)5UL, null },
                new object[] { nameof(EverySetter.Decimal), 1.5m, 1.501m, 2.5m },
                new object[] { nameof(EverySetter.DecimalN), (decimal?)1.5m, (decimal?)1.499m, null },
                new object[] { nameof(EverySetter.Double), 1.5, 1.501, 2.5 },
                new object[] { nameof(EverySetter.DoubleN), (double?)1.5, (double?)1.4999, null },
                new object[] { nameof(EverySetter.Float), 1.5f, 1.501f, 2.5f },
                new object[] { nameof(EverySetter.FloatN), (float?)1.5f, (float?)1.499f, null },
                new object[] { nameof(EverySetter.Date), new DateTime(2026, 1, 2), new DateTime(2026, 1, 2, 13, 0, 0),
                    new DateTime(2026, 2, 3) },
                new object[] { nameof(EverySetter.DateN), (DateTime?)new DateTime(2026, 1, 2),
                    (DateTime?)new DateTime(2026, 1, 2, 13, 0, 0), null },
                // the same moment at another offset is another value
                new object[] { nameof(EverySetter.Moment), moment, moment, moment.ToOffset(TimeSpan.Zero) },
                new object[] { nameof(EverySetter.MomentN), (DateTimeOffset?)moment, (DateTimeOffset?)moment, null },
                new object[] { nameof(EverySetter.Span), TimeSpan.FromHours(1), TimeSpan.FromMinutes(60),
                    TimeSpan.FromHours(2) },
                new object[] { nameof(EverySetter.SpanN), (TimeSpan?)TimeSpan.FromHours(1),
                    (TimeSpan?)TimeSpan.FromMinutes(60), null },
                new object[] { nameof(EverySetter.Bool), true, true, false },
                new object[] { nameof(EverySetter.BoolN), (bool?)true, (bool?)true, null },
                new object[] { nameof(EverySetter.Status), Status.Posted, Status.Posted, Status.Cancelled },
                new object[] { nameof(EverySetter.StatusN), (Status?)Status.Posted, (Status?)Status.Posted, null },
                new object[] { nameof(EverySetter.Customer), new TestCustomerLookup("c1", "A"),
                    new TestCustomerLookup("c1", "B"), new TestCustomerLookup("c2", "C") },
                new object[] { nameof(EverySetter.CustomerId), new DomainEntityIdentity<Customer>("c1"),
                    new DomainEntityIdentity<Customer>("C1"), new DomainEntityIdentity<Customer>("c2") },
                new object[] { nameof(EverySetter.Resource), resource, resource, new Disposable() },
                new object[] { nameof(EverySetter.Kid), kid, kid, TestData.StoredLine(context, "k2") }
            };
        }

        [Theory]
        [MemberData(nameof(Rows))]
        public void Setter_Changed_SameValue_Locked_SuspendedValidation(string property, object first,
            object equalToFirst, object second)
        {
            var rule = new CountingRule();
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(rule))
                { NotifyPropertyChangedEnabled = true };
            target.Clean();
            var info = typeof(EverySetter).GetProperty(property);
            var events = new EventRecorder(target);

            // a change: set, dirty, rules checked, notified
            var calls = rule.Calls;
            info.SetValue(target, first);
            Assert.True(target.LastResult, "changed: returns true");
            Assert.True(target.IsDirty, "changed: dirty");
            Assert.Equal(calls + 1, rule.Calls);
            Assert.Equal(new[] { "Changed:" + property }, events.Of("Changed"));
            var stored = info.GetValue(target);

            // the same value as stored: nothing
            target.Clean();
            events.Clear();
            calls = rule.Calls;
            info.SetValue(target, equalToFirst);
            Assert.False(target.LastResult, "same value: returns false");
            Assert.False(target.IsDirty, "same value: stays clean");
            Assert.Empty(events.All);
            Assert.Equal(calls, rule.Calls);
            AssertStored(stored, info.GetValue(target));

            // locked: refused quietly, the bindings told to show the value kept
            target.LockAll = true;
            events.Clear();
            info.SetValue(target, second);
            Assert.False(target.LastResult, "locked: returns false");
            Assert.False(target.IsDirty, "locked: stays clean");
            Assert.Equal(calls, rule.Calls);
            AssertStored(stored, info.GetValue(target));
            Assert.Equal(new[] { "Changed:" + property }, events.Of("Changed"));

            // suspended validation: set, dirty and notified, no rule checked
            target.LockAll = false;
            events.Clear();
            using (target.SuspendValidation()) info.SetValue(target, second);
            Assert.True(target.LastResult, "suspended validation: returns true");
            Assert.True(target.IsDirty, "suspended validation: dirty");
            Assert.Equal(calls, rule.Calls);
            Assert.Equal(second, info.GetValue(target));
            Assert.Equal(new[] { "Changed:" + property }, events.Of("Changed"));
        }

        private static void AssertStored(object stored, object actual)
        {
            // a class instance is kept (an equal one is no change)
            if (null != stored && !stored.GetType().IsValueType) Assert.Same(stored, actual);
            else Assert.Equal(stored, actual);
        }

        [Fact]
        public void EveryValueSetterOverload_HasARow()
        {
            var overloads = typeof(DomainObject<EverySetter>)
                .GetMethods(BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(IsValueSetter)
                .Select(Key)
                .ToList();
            var covered = Rows()
                .Select(r => typeof(EverySetter).GetProperty((string)r[0]))
                .SelectMany(CalledSetters)
                .Select(Key)
                .ToList();

            Assert.Equal(overloads.Count, overloads.Distinct().Count());
            Assert.Empty(overloads.Except(covered));
        }

        [Fact]
        public void EveryValueSetterOverload_AcceptedByTheSetterConventions()
        {
            var report = ConventionRun.Run(CarmaRules.TrackedSetters, typeof(EverySetter));

            Assert.True(report.Count < 1, ConventionRun.Messages(report));
        }

        private static bool IsValueSetter(MethodInfo method)
            => method.Name.StartsWith("Set", StringComparison.Ordinal)
                && method.Name.EndsWith("PropertyValue", StringComparison.Ordinal);

        // the value setters a property's setter calls, read from its IL (call and callvirt)
        private static IEnumerable<MethodInfo> CalledSetters(PropertyInfo property)
        {
            var setter = property.SetMethod;
            var il = setter.GetMethodBody().GetILAsByteArray();
            var result = new List<MethodInfo>();
            for (var i = 0; i + 4 < il.Length; i++)
            {
                if (il[i] != 0x28 && il[i] != 0x6F) continue;
                try
                {
                    if (setter.Module.ResolveMethod(BitConverter.ToInt32(il, i + 1)) is MethodInfo method
                        && IsValueSetter(method)) result.Add(method);
                }
                catch (ArgumentException) { }
            }
            return result;
        }

        private static string Key(MethodInfo method)
        {
            if (method.IsGenericMethod) method = method.GetGenericMethodDefinition();
            return method.Name + "(" + string.Join(",", method.GetParameters().Select(p => TypeName(p.ParameterType)))
                + ")";
        }

        private static string TypeName(Type type)
        {
            if (type.IsByRef) return TypeName(type.GetElementType()) + "&";
            if (!type.IsGenericType) return type.Name;
            return type.Name.Substring(0, type.Name.IndexOf('`')) + "<"
                + string.Join(",", type.GetGenericArguments().Select(TypeName)) + ">";
        }

        // ---- the outcomes particular to a setter

        [Fact]
        public void Identity_EqualOtherInstance_NoChange_StoredInstanceKept()
        {
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(new CountingRule()));
            var stored = new DomainEntityIdentity<Customer>("c1");
            target.CustomerId = stored;
            target.Clean();

            target.CustomerId = new DomainEntityIdentity<Customer>(" C1 ");
            var unchanged = !target.LastResult && !target.IsDirty;
            target.CustomerId = null;

            Assert.True(unchanged);
            Assert.True(target.LastResult);
            Assert.Null(target.CustomerId);
        }

        [Fact]
        public void Identity_FromString_ImplicitConversion_Compared()
        {
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(new CountingRule()));
            target.CustomerId = "c1";
            target.Clean();

            target.CustomerId = "C1";

            Assert.False(target.LastResult);
            Assert.False(target.IsDirty);
        }

        [Fact]
        public void DateTimeOffset_SameMomentOtherOffset_IsAChange_StoresTheOffset()
        {
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(new CountingRule()));
            var local = new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.FromHours(2));
            target.Moment = local;
            target.Clean();

            target.Moment = local.ToUniversalTime();

            Assert.True(target.LastResult);
            Assert.Equal(TimeSpan.Zero, target.Moment.Offset);
        }

        [Fact]
        public void Float_RoundsToDigits_NaNOrInfinityThrows()
        {
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(new CountingRule()));

            target.Float = 1.23456f;
            target.FloatN = 2.345f;

            Assert.Equal(1.23f, target.Float);
            Assert.Equal(2.35f, target.FloatN);
            Assert.Throws<ArgumentException>(() => target.Float = float.NaN);
            Assert.Throws<ArgumentException>(() => target.FloatN = float.PositiveInfinity);
            Assert.Equal(1.23f, target.Float);
        }

        [Fact]
        public void Sanitized_StoresTheSanitizedText_NullIsEmpty()
        {
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(new CountingRule()));

            target.SingleLine = "  Ann \t Lee\u202E\r\n ";
            target.MultiLine = "\r\nfirst  \rsecond\u0007\n\n";
            var single = target.SingleLine;
            var multi = target.MultiLine;
            target.SingleLine = null;

            Assert.Equal("Ann Lee", single);
            Assert.Equal("first\r\nsecond", multi);
            Assert.Equal(string.Empty, target.SingleLine);
        }

        [Fact]
        public void Sanitized_StoredUnsanitizedText_ComparedAsSanitized_NotRewritten()
        {
            var target = new EverySetter(new DomainTestContext().WithRule<ICountingRule>(new CountingRule()));
            target.SetSingleLineRaw("Ann\u00A0Lee");
            target.Clean();

            target.SingleLine = "Ann Lee";

            Assert.False(target.LastResult);
            Assert.False(target.IsDirty);
            Assert.Equal("Ann\u00A0Lee", target.SingleLine);
        }

        [Fact]
        public void Sanitized_IgnoreCase_Honoured()
        {
            var order = new SanitizedName(new DomainTestContext());
            order.Name = "Ann";
            order.Clean();

            order.Name = "ANN\u200B";

            Assert.False(order.LastResult);
            Assert.Equal("Ann", order.Name);
        }

        [Fact]
        public void Sanitized_NoneMode_AsThePlainSetter_Trimmed()
        {
            var target = new SanitizedName(new DomainTestContext());

            target.Plain = "  a\u200B  ";

            Assert.Equal("a\u200B", target.Plain);
        }

        private sealed class SanitizedName : DomainObject<SanitizedName>
        {
            private string _name;
            private string _plain;

            public SanitizedName(IDomainContext context) : base(context) { }

            public string Name
            {
                get => _name;
                set => LastResult = SetPropertyValue(ref _name, value, TextSanitizing.SingleLine, ignoreCase: true);
            }

            public string Plain
            {
                get => _plain;
                set => LastResult = SetPropertyValue(ref _plain, value, TextSanitizing.None);
            }

            [System.ComponentModel.Browsable(false)]
            [A5Soft.CARMA.Domain.Metadata.DataAnnotations.IgnorePropertyMetadata]
            public bool LastResult { get; private set; }

            public void Clean() => MarkClean();
        }
    }
}
