using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests
{
    public class SetterTests
    {
        private readonly DomainTestContext _context = new DomainTestContext();

        private Order CleanOrder(bool notify = true)
        {
            var order = TestData.StoredOrder(_context);
            order.NotifyPropertyChangedEnabled = notify;
            return order;
        }

        public static IEnumerable<object[]> ValueTypeData => new List<object[]>
        {
            new object[] { nameof(AllTypes.Int), 5, 7 },
            new object[] { nameof(AllTypes.IntN), (int?)5, null },
            new object[] { nameof(AllTypes.UInt), 5u, 7u },
            new object[] { nameof(AllTypes.UIntN), (uint?)5u, null },
            new object[] { nameof(AllTypes.Short), (short)5, (short)7 },
            new object[] { nameof(AllTypes.ShortN), (short?)5, null },
            new object[] { nameof(AllTypes.UShort), (ushort)5, (ushort)7 },
            new object[] { nameof(AllTypes.UShortN), (ushort?)5, null },
            new object[] { nameof(AllTypes.Byte), (byte)5, (byte)7 },
            new object[] { nameof(AllTypes.ByteN), (byte?)5, null },
            new object[] { nameof(AllTypes.SByte), (sbyte)5, (sbyte)-7 },
            new object[] { nameof(AllTypes.SByteN), (sbyte?)5, null },
            new object[] { nameof(AllTypes.Long), 5L, 7L },
            new object[] { nameof(AllTypes.LongN), (long?)5L, null },
            new object[] { nameof(AllTypes.ULong), 5UL, 7UL },
            new object[] { nameof(AllTypes.ULongN), (ulong?)5UL, null },
            new object[] { nameof(AllTypes.Char), 'a', 'b' },
            new object[] { nameof(AllTypes.CharN), (char?)'a', null },
            new object[] { nameof(AllTypes.Guid), new Guid("11111111-1111-1111-1111-111111111111"), Guid.Empty },
            new object[] { nameof(AllTypes.GuidN), (Guid?)new Guid("11111111-1111-1111-1111-111111111111"), null },
            new object[] { nameof(AllTypes.Bool), true, false },
            new object[] { nameof(AllTypes.BoolN), (bool?)true, null }
        };

        [Theory]
        [MemberData(nameof(ValueTypeData))]
        public void SetPropertyValue_ValueTypes_ChangeAndNoChange(string property, object first, object second)
        {
            var target = new AllTypes(_context);
            target.Clean();
            target.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(target);
            var info = typeof(AllTypes).GetProperty(property);

            info.SetValue(target, first);
            var changed = target.LastResult;
            var dirty = target.IsDirty;
            target.Clean();
            events.Clear();
            info.SetValue(target, first);
            var unchanged = target.LastResult;
            var stayedClean = !target.IsDirty;
            info.SetValue(target, second);

            Assert.True(changed);
            Assert.True(dirty);
            Assert.False(unchanged);
            Assert.True(stayedClean);
            Assert.True(target.LastResult);
            Assert.Equal(second, info.GetValue(target));
            Assert.Equal(new[] { "Changed:" + property }, events.All);
        }

        [Fact]
        public void SetPropertyValue_String_TrimsByDefault_KeepsWhenAsked_NullIsEmpty()
        {
            var order = CleanOrder();

            order.Name = "  a  ";
            var trimmed = order.Name;
            order.SetNameUntrimmed("  b ");
            var untrimmed = order.Name;
            order.Name = null;

            Assert.Equal("a", trimmed);
            Assert.Equal("  b ", untrimmed);
            Assert.Equal(string.Empty, order.Name);
        }

        [Fact]
        public void SetPropertyValue_String_IgnoreCase_NoChange_KeepsStoredCasing()
        {
            var order = CleanOrder();
            order.Name = "Abc";
            order.Clean();

            var result = order.SetNameWithIgnoreCase("ABC");

            Assert.False(result);
            Assert.Equal("Abc", order.Name);
            Assert.False(order.IsDirty);
        }

        [Fact]
        public void SetPropertyValue_String_WhitespaceOnlyDifference_NoChange()
        {
            var order = CleanOrder();
            order.Name = "a";
            order.Clean();

            order.Name = "  a ";

            Assert.False(order.LastResult);
            Assert.False(order.IsDirty);
        }

        [Fact]
        public void SetPropertyValue_Decimal_RoundsToDigits()
        {
            var order = CleanOrder();

            order.Amount = 1.005m;
            var rounded = order.Amount;
            order.Clean();
            order.Amount = 1.0149m;

            Assert.Equal(1.01m, rounded);
            Assert.False(order.LastResult);
            Assert.False(order.IsDirty);
        }

        [Fact]
        public void SetPropertyValue_Decimal_DigitsOutOfRange_Throws()
        {
            var order = CleanOrder();

            Assert.Throws<ArgumentOutOfRangeException>(() => order.SetAmountDigits(1m, 29));
        }

        [Fact]
        public void SetPropertyValue_NullableDecimal_NullTransitions()
        {
            var target = new AllTypes(_context);

            target.DecimalN = null;
            var nullToNull = target.LastResult;
            target.DecimalN = 2.345m;
            var nullToValue = target.LastResult;
            var stored = target.DecimalN;
            target.DecimalN = null;

            Assert.False(nullToNull);
            Assert.True(nullToValue);
            Assert.Equal(2.35m, stored);
            Assert.True(target.LastResult);
            Assert.Null(target.DecimalN);
        }

        [Fact]
        public void SetPropertyValue_Double_RoundsToDigits()
        {
            var order = CleanOrder();
            order.Rate = 1;
            order.Clean();

            order.Rate = 1.004;
            var noChange = !order.LastResult;
            order.Rate = 1.006;

            Assert.True(noChange);
            Assert.Equal(1.01, order.Rate);
        }

        [Fact]
        public void SetPropertyValue_Double_NaNOrInfinity_Throws()
        {
            var order = CleanOrder();
            var target = new AllTypes(_context);

            Assert.Throws<ArgumentException>(() => order.Rate = double.NaN);
            Assert.Throws<ArgumentException>(() => order.Rate = double.PositiveInfinity);
            Assert.Throws<ArgumentException>(() => target.DoubleN = double.NaN);
            Assert.Throws<ArgumentException>(() => target.DoubleN = double.NegativeInfinity);
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        public void SetPropertyValue_Double_StoredNonFinite_AnyNumberReplaces(double stored)
        {
            var order = CleanOrder();
            order.SetRateRaw(stored);

            order.Rate = 5;

            Assert.True(order.LastResult);
            Assert.Equal(5.0, order.Rate);
            Assert.True(order.IsDirty);
        }

        [Fact]
        public void SetPropertyValue_DateTime_IgnoreTime_StoresDate_SameDateNoChange()
        {
            var order = CleanOrder();

            order.Date = new DateTime(2026, 5, 1, 13, 45, 0);
            var stored = order.Date;
            order.Clean();
            order.Date = new DateTime(2026, 5, 1, 8, 0, 0);

            Assert.Equal(new DateTime(2026, 5, 1), stored);
            Assert.False(order.LastResult);
        }

        [Fact]
        public void SetPropertyValue_DateTime_WithTime_ComparesExactly()
        {
            var order = CleanOrder();
            order.Stamp = new DateTime(2026, 5, 1, 10, 0, 0);
            order.Clean();

            order.Stamp = new DateTime(2026, 5, 1, 10, 0, 1);

            Assert.True(order.LastResult);
            Assert.Equal(new DateTime(2026, 5, 1, 10, 0, 1), order.Stamp);
        }

        [Fact]
        public void SetPropertyValue_NullableDateTime_NullTransitions()
        {
            var order = CleanOrder();

            order.Due = null;
            var nullToNull = order.LastResult;
            order.Due = new DateTime(2026, 5, 1);
            var nullToValue = order.LastResult;
            order.Due = null;

            Assert.False(nullToNull);
            Assert.True(nullToValue);
            Assert.True(order.LastResult);
            Assert.Null(order.Due);
        }

        [Fact]
        public void SetEnumPropertyValue_Defined_Sets_SameNoChange()
        {
            var order = CleanOrder();

            order.Status = Status.Posted;
            var changed = order.LastResult;
            order.Status = Status.Posted;

            Assert.True(changed);
            Assert.False(order.LastResult);
            Assert.Equal(Status.Posted, order.Status);
        }

        [Fact]
        public void SetEnumPropertyValue_Undefined_ThrowsAndKeepsValue()
        {
            var order = CleanOrder();
            order.Status = Status.Posted;

            Assert.Throws<ArgumentOutOfRangeException>(() => order.Status = (Status)99);
            Assert.Equal(Status.Posted, order.Status);
        }

        [Fact]
        public void SetEnumPropertyValue_Flags_CombinationSets_UndeclaredBitThrows()
        {
            var order = CleanOrder();

            order.Options = Options.A | Options.C;

            Assert.Equal(Options.A | Options.C, order.Options);
            Assert.Throws<ArgumentOutOfRangeException>(() => order.Options = (Options)8);
            Assert.Equal(Options.A | Options.C, order.Options);
        }

        [Fact]
        public void SetEnumPropertyValue_Nullable_NullDefinedUndefined()
        {
            var order = CleanOrder();

            order.Filter = null;
            var nullToNull = order.LastResult;
            order.Filter = Status.Posted;
            var nullToValue = order.LastResult;
            Assert.Throws<ArgumentOutOfRangeException>(() => order.Filter = (Status)999);
            var kept = order.Filter;
            order.Filter = null;

            Assert.False(nullToNull);
            Assert.True(nullToValue);
            Assert.Equal(Status.Posted, kept);
            Assert.True(order.LastResult);
            Assert.Null(order.Filter);
        }

        [Fact]
        public void SetEnumPropertyValue_NullableFlags_UndeclaredBitThrows()
        {
            var order = CleanOrder();

            order.OptionsOrNull = Options.B;

            Assert.Throws<ArgumentOutOfRangeException>(() => order.OptionsOrNull = (Options)16);
            Assert.Equal(Options.B, order.OptionsOrNull);
        }

        [Fact]
        public void SetLookupPropertyValue_SameIdOtherInstance_NoChange()
        {
            var order = CleanOrder();
            order.Customer = new TestCustomerLookup("c1", "First");
            order.Clean();

            order.Customer = new TestCustomerLookup("C1", "Renamed");

            Assert.False(order.LastResult);
            Assert.Equal("First", order.Customer.Name);
        }

        [Fact]
        public void SetLookupPropertyValue_OtherId_Sets_NullTransitions()
        {
            var order = CleanOrder();

            order.Customer = new TestCustomerLookup("c1", "First");
            var set = order.LastResult;
            order.Customer = new TestCustomerLookup("c2", "Second");
            var other = order.LastResult;
            order.Customer = null;
            var toNull = order.LastResult;
            order.Customer = null;

            Assert.True(set);
            Assert.True(other);
            Assert.True(toNull);
            Assert.False(order.LastResult);
        }

        [Fact]
        public void SetObjectPropertyValue_ComparesByReference()
        {
            var order = CleanOrder();
            var first = new Uri("http://example.com/a");
            order.Link = first;

            order.Link = new Uri("http://example.com/a");
            var equalOtherInstance = order.LastResult;
            var current = order.Link;
            order.Link = current;

            Assert.True(equalOtherInstance);
            Assert.False(order.LastResult);
        }

        [Fact]
        public void SetObjectPropertyValue_Stateful_Throws()
        {
            var order = CleanOrder();

            var ex = Assert.Throws<InvalidOperationException>(() => order.Link = new OrderLine(_context));

            Assert.Contains("SetChildPropertyValue", ex.Message);
        }

        [Fact]
        public void SetObjectPropertyValue_Lookup_Throws()
        {
            var order = CleanOrder();

            var ex = Assert.Throws<InvalidOperationException>(()
                => order.Link = new TestCustomerLookup("c1", "A"));

            Assert.Contains("SetLookupPropertyValue", ex.Message);
        }

        [Fact]
        public void SetObjectPropertyValue_DisposeOld_DisposesOldOnly()
        {
            var order = CleanOrder();
            var first = new Disposable();
            var second = new Disposable();
            order.Resource = first;

            order.Resource = first;
            var sameNotDisposed = !first.IsDisposed;
            order.Resource = second;

            Assert.True(sameNotDisposed);
            Assert.True(first.IsDisposed);
            Assert.False(second.IsDisposed);
        }

        [Fact]
        public void SetObjectPropertyValue_Locked_DoesNotDispose()
        {
            var locked = new Locked(_context);
            var old = new Disposable();
            locked.SetResourceRaw(old);

            locked.Resource = new Disposable();

            Assert.False(locked.LastResult);
            Assert.Same(old, locked.Resource);
            Assert.False(old.IsDisposed);
        }

        [Fact]
        public void Setter_CalledFromMethodWithoutName_Throws()
        {
            var order = CleanOrder();

            Assert.Throws<InvalidOperationException>(() => order.SetNameFromMethod("changed"));
        }

        [Fact]
        public void Setter_CalledFromMethodWithName_Sets()
        {
            var order = CleanOrder();

            var result = order.SetNameNamed("changed");

            Assert.True(result);
            Assert.Equal("changed", order.Name);
        }

        [Fact]
        public void Setter_UnchangedValueWithoutName_NoError()
        {
            // documented: the name is checked on the first real change only
            var order = CleanOrder();

            var result = order.SetNameFromMethod(order.Name);

            Assert.False(result);
        }

        [Fact]
        public void EnsurePropertyName_ExplicitInterfaceShortName_Accepted()
        {
            var order = CleanOrder();

            Assert.Equal("Error", order.Ensure("Error"));
            Assert.Equal(nameof(Order.Name), order.Ensure(nameof(Order.Name)));
        }

        [Fact]
        public void EnsurePropertyName_NullOrUnknown_Throws()
        {
            var order = CleanOrder();

            Assert.Throws<ArgumentNullException>(() => order.Ensure(null));
            Assert.Throws<InvalidOperationException>(() => order.Ensure("NoSuchProperty"));
        }

        [Fact]
        public void ApplyValue_Stateful_Throws()
        {
            var order = CleanOrder();

            Assert.Throws<InvalidOperationException>(() => order.ApplyLink(new OrderLine(_context)));
        }

        [Fact]
        public void ApplyValue_Locked_ReturnsFalse_NotifiesUnchangedValue()
        {
            var locked = new Locked(_context) { NotifyPropertyChangedEnabled = true };
            var events = new EventRecorder(locked);

            locked.Note = "changed";

            Assert.False(locked.LastResult);
            Assert.Null(locked.Note);
            Assert.Equal(new[] { "Changed:Note" }, events.All);
        }

        [Fact]
        public void ApplyValue_PostProcessing_ReplacesPropertyHasChanged_StillDirty()
        {
            var order = CleanOrder();
            var events = new EventRecorder(order);
            var called = false;

            var result = order.ApplyName("changed", () => called = true);

            Assert.True(result);
            Assert.True(called);
            Assert.True(order.IsDirty);
            Assert.Empty(events.Of("Changed"));
        }

        [Fact]
        public void ApplyValue_Sequence_ChangingThenAssignThenChanged()
        {
            var order = CleanOrder();
            order.NotifyPropertyChangingEnabled = true;
            order.Name = "old";
            var seen = new List<string>();
            order.PropertyChanging += (s, e) => seen.Add("changing:" + order.Name);
            order.PropertyChanged += (s, e) => seen.Add("changed:" + order.Name);

            order.Name = "new";

            Assert.Equal(new[] { "changing:old", "changed:new" }, seen);
        }

        [Fact]
        public void PropertyHasChanged_ChecksRulesOfDependents()
        {
            var criteria = new Criteria(_context) { To = new DateTime(2026, 5, 1), From = new DateTime(2026, 4, 1) };
            var valid = criteria.IsValid;

            criteria.From = new DateTime(2026, 6, 1);

            Assert.True(valid);
            Assert.False(criteria.IsValid);
            Assert.NotNull(criteria.BrokenRules.GetFirstBrokenRule(nameof(Criteria.To)));
        }

        [Fact]
        public void PropertiesHaveChanged_SeveralNames_DirtyAndNotified()
        {
            var order = TestData.StoredOrder(new DomainTestContext(BindingMode.Wpf));
            order.NotifyPropertyChangedEnabled = true;
            var events = new EventRecorder(order);

            order.ChangedMany(nameof(Order.Name), nameof(Order.Amount));

            Assert.True(order.IsDirty);
            // in WPF mode the state that changed too (B103)
            Assert.Equal(new[] { "Changed:Name", "Changed:Amount", "Changed:IsDirty", "Changed:IsSavable" },
                events.All);
        }

        [Fact]
        public void CheckPropertyRules_NoNames_Throws()
        {
            var order = CleanOrder();

            Assert.Throws<ArgumentNullException>(() => order.CheckRulesOf());
        }

        [Fact]
        public void Setter_Locked_ReturnsFalse_ValueKept_ForEachFamily()
        {
            var locked = new Locked(_context);
            locked.Clean();
            var results = new List<bool>();

            locked.Note = "x"; results.Add(locked.LastResult);
            locked.Amount = 1m; results.Add(locked.LastResult);
            locked.Rate = 1; results.Add(locked.LastResult);
            locked.Day = new DateTime(2026, 1, 1); results.Add(locked.LastResult);
            locked.Flag = true; results.Add(locked.LastResult);
            locked.Status = Status.Posted; results.Add(locked.LastResult);
            locked.Customer = new TestCustomerLookup("c1", "A"); results.Add(locked.LastResult);
            locked.Resource = new Disposable(); results.Add(locked.LastResult);
            locked.Kid = new OrderLine(_context); results.Add(locked.LastResult);
            locked.Name = "unlocked";

            Assert.All(results, r => Assert.False(r));
            Assert.Null(locked.Note);
            Assert.Equal(0m, locked.Amount);
            Assert.Equal(Status.Draft, locked.Status);
            Assert.Null(locked.Kid);
            Assert.True(locked.LastResult);
            Assert.True(locked.IsDirty);
        }

        [Fact]
        public void Setter_InSuspendValidation_NoBrokenRuleChange()
        {
            var line = TestData.StoredLine(_context, "l1");
            line.Name = "";
            Assert.False(line.IsValid);

            using (line.SuspendValidation()) line.Name = "fixed";

            Assert.False(line.IsValid);
        }

        [Fact]
        public void Setter_InSuspendBindings_NoNotification_StillDirty()
        {
            var order = CleanOrder();
            var events = new EventRecorder(order);

            using (order.SuspendBindings()) order.Name = "changed";

            Assert.Empty(events.All);
            Assert.True(order.IsDirty);
            Assert.Equal("changed", order.Name);
        }

        public static IEnumerable<object[]> FamilyData => new List<object[]>
        {
            new object[] { nameof(Order.Name), "x" },
            new object[] { nameof(Order.Amount), 1.5m },
            new object[] { nameof(Order.Rate), 2.5 },
            new object[] { nameof(Order.Date), new DateTime(2026, 2, 3) },
            new object[] { nameof(Order.Due), (DateTime?)new DateTime(2026, 2, 3) },
            new object[] { nameof(Order.Status), Status.Cancelled },
            new object[] { nameof(Order.Filter), (Status?)Status.Draft },
            new object[] { nameof(Order.Options), Options.B }
        };

        [Theory]
        [MemberData(nameof(FamilyData))]
        public void Setter_ReturnValue_MatchesChange(string property, object value)
        {
            var order = CleanOrder();
            var info = typeof(Order).GetProperty(property);

            info.SetValue(order, value);
            var first = order.LastResult;
            info.SetValue(order, value);

            Assert.True(first);
            Assert.False(order.LastResult);
        }

        [Fact]
        public void Setter_NotifyChangingEnabled_RaisesChangingBeforeChanged()
        {
            var order = CleanOrder();
            order.NotifyPropertyChangingEnabled = true;
            var events = new EventRecorder(order);

            order.Amount = 3m;

            Assert.Equal(new[] { "Changing:Amount", "Changed:Amount" }, events.All);
        }
    }
}
