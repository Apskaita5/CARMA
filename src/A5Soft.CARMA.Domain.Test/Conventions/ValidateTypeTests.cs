using System;
using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.CommonRules;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;
using A5Soft.CARMA.Domain.Tests.Fixtures.Validation;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    // the declaration checks of DomainConventions.ValidateType, run when metadata is built and by Carma.DomainMetadata
    public class ValidateTypeTests
    {
        private static string Single(Type type)
        {
            var violations = DomainConventions.ValidateType(type);
            Assert.True(violations.Count == 1, string.Join(" | ", violations));
            Assert.Equal(type, violations[0].Subject);
            Assert.Equal(ConventionSeverity.Error, violations[0].Severity);
            return $"{violations[0].Path}: {violations[0].Message}";
        }

        [Theory]
        [InlineData(typeof(CvStringRuleOnInt), "A: [MaxLength] applies to string properties only, not Int32")]
        [InlineData(typeof(CvDateSanityOnString), "A: [DateSanity] applies to DateTime properties only, not String")]
        [InlineData(typeof(CvMaxFileSizeOnDecimal), "A: [MaxFileSize] applies to int or long properties only, not Decimal")]
        [InlineData(typeof(CvMinValueOnString), "A: [MinValue] applies to numeric properties only, not String")]
        [InlineData(typeof(CvItemCountOnString), "A: [ItemCount] applies to child list properties only, not String")]
        [InlineData(typeof(CvSamePeriodOnInt), "A: [SamePeriod] applies to DateTime or DateTimeOffset properties only, not Int32")]
        [InlineData(typeof(CvGreaterThanOnBool), "A: [GreaterThan] compares by order, which Boolean has not: use a number or a date")]
        [InlineData(typeof(CvReferenceTypeMismatch), "A: [LessThan] compares with R (Int32), which is not of the same type as the property (Int64)")]
        [InlineData(typeof(CvUnknownReference), "A: [EqualTo] names reference property Nope, which is not a property of the type with metadata")]
        [InlineData(typeof(CvSelfReference), "A: [NotBothSet] names the property itself as the reference property")]
        [InlineData(typeof(CvVatIdWrongCountry), "A: [VatId] names country property C, which is not of type string")]
        [InlineData(typeof(CvEnabledNotBool), "A: [MaxLength] names EnabledProperty Flag, which is not of type bool")]
        [InlineData(typeof(CvAllowedValuesOnString), "A: has an allowed values rule (IVdRightsAllowedRule), but is neither a lookup nor an enum")]
        public void RuleApplicability_WrongType_OneViolation(Type type, string expected)
        {
            Assert.Equal(expected, Single(type));
        }

        [Fact]
        public void NationalId_PersonAndCountryOfWrongTypes_BothReported()
        {
            var messages = DomainConventions.ValidateType(typeof(CvNationalIdWrongTypes)).Select(v => v.Message).ToList();

            Assert.Equal(new[]
            {
                "[NationalId] names person property P, which is not of type bool",
                "[NationalId] names country property C, which is not of type string"
            }, messages);
        }

        [Fact]
        public void KeyReference_OnDecimal_Violation()
        {
            Assert.Equal("Amount: [Required] is a key reference, but Decimal is not a key type (string, Guid, an integral " +
                "number, a lookup or an identity)", Single(typeof(CrBadKey)));
        }

        [Fact]
        public void KeyReference_OnKeyTypes_NoViolation()
        {
            Assert.Empty(DomainConventions.ValidateType(typeof(CvGoodKeys)));
        }

        [Fact]
        public void EntityRule_EnabledPropertyUnknownOrNotBool_Violations()
        {
            Assert.Equal(": [PeriodOrder] names EnabledProperty Nope, which is not a property of the type with metadata",
                Single(typeof(CvEntityEnabledUnknown)));
            Assert.Equal(": [PeriodOrder] names EnabledProperty Count, which is not of type bool",
                Single(typeof(CvEntityEnabledNotBool)));
        }

        [Fact]
        public void EntityRule_UnknownRelatedProperty_Violation()
        {
            Assert.Equal(": [PeriodOrder] names related property Unknown, which is not a property of the type with metadata",
                Single(typeof(VdBadRelatedPeriod)));
        }

        [Fact]
        public void PropertyShape_OwnWriteOnly()
        {
            Assert.Equal("Code: has a public setter but no public getter: use a method to pass a value in",
                Single(typeof(MdWriteOnly)));
        }

        [Fact]
        public void PropertyShape_InheritedWriteOnly_NamesTheDeclarer()
        {
            Assert.Equal("Code: has a public setter but no public getter (declared by MdWriteOnlyBase): use a method to " +
                "pass a value in", Single(typeof(MdWriteOnlyDerived)));
        }

        [Fact]
        public void PropertyShape_ClassHiding_OwnAndInAMiddleClass()
        {
            Assert.Equal("Code: hides MdHiddenBase.Code with new: rename it, or override a virtual property",
                Single(typeof(MdHidingClass)));
            Assert.Equal("Code: hides CvHiddenBase.Code with new (declared by CvHidingMiddle): rename it, or override a " +
                "virtual property", Single(typeof(CvHidingLeaf)));
        }

        [Fact]
        public void PropertyShape_InterfaceHidingTwoLevelsUp()
        {
            Assert.Equal("Code: hides ICvLevel0.Code with new (declared by ICvLevel1): rename it, or override a virtual " +
                "property", Single(typeof(ICvLevel2)));
        }

        [Fact]
        public void PropertyShape_Override_NoViolation()
        {
            Assert.Empty(DomainConventions.ValidateType(typeof(CvOverride)));
            Assert.Empty(DomainConventions.ValidateType(typeof(CvCorrect)));
        }

        [Fact]
        public void DomainMetadataRule_BaseCheckedWithItsDerivedTypes_ReportedOnceOnTheBase()
        {
            var report = ConventionRun.Run(CarmaRules.DomainMetadata,
                typeof(CvShapeBase), typeof(CvShapeFirst), typeof(CvShapeSecond), typeof(CvShapeThird));

            Assert.Equal(new[] { "CvShapeBase.Code: has a public setter but no public getter: use a method to pass a " +
                "value in [Carma.DomainMetadata, Error]" }, ConventionRun.Describe(report));
        }

        [Fact]
        public void DomainMetadataRule_DerivedTypeCheckedAlone_ReportedOnIt()
        {
            var report = ConventionRun.Run(CarmaRules.DomainMetadata, typeof(CvShapeFirst));

            Assert.Equal(new[] { "CvShapeFirst.Code: has a public setter but no public getter (declared by CvShapeBase): " +
                "use a method to pass a value in [Carma.DomainMetadata, Error]" }, ConventionRun.Describe(report));
        }

        [Theory]
        [InlineData(typeof(MdBadDataKind), "Count: declares data kind Email, which is not compatible with its type Int32")]
        [InlineData(typeof(CvRoundOrderOutOfRange), "A: declares round order 30, out of range 0..28")]
        [InlineData(typeof(CvRoundOrderNotApplicable), "A: declares a round order, which is not applicable to data kind Text")]
        [InlineData(typeof(CvLinesNotApplicable), "A: declares a line count, which is not applicable to data kind Text")]
        [InlineData(typeof(CvListColumnOutsideAList), "A: declares [ListColumn], but the type is not a list item (a query result item or a child domain object)")]
        [InlineData(typeof(CvDigitsMismatch), "A: rounds to 4 decimal places, but rule MinValueAttribute evaluates 2 significant digits: use the same app level constant for both")]
        [InlineData(typeof(CvForeignDisplay), "A: carries System.ComponentModel.DataAnnotations.DisplayAttribute, which CARMA ignores: use A5Soft.CARMA.Domain.Metadata.DataAnnotations.DisplayAttribute")]
        [InlineData(typeof(CvIgnoredWithMetadata), "A: is ignored by metadata ([IgnorePropertyMetadata]), so its metadata attributes have no effect")]
        [InlineData(typeof(CvLookupDisplayOnPlainType), ": declares [LookupDisplay], but is not a lookup (ILookup<T>)")]
        [InlineData(typeof(CvLookupDisplayDuplicate), ": [LookupDisplay] lists Code more than once")]
        [InlineData(typeof(CvAmbiguousUseCase), ": inherits [UseCaseDescription] from unrelated interfaces (ICvUseCaseA, ICvUseCaseB): declare its own")]
        public void KindsListsAndDescriptions_OneViolation(Type type, string expected)
        {
            Assert.Equal(expected, Single(type));
        }

        [Fact]
        public void ListColumn_OperationsAndSummaryNotApplicable()
        {
            var messages = DomainConventions.ValidateType(typeof(CvListColumnRow)).Select(v => $"{v.Path}: {v.Message}");

            Assert.Equal(new[]
            {
                "File: declares list operations Sort, which are not applicable to data kind File",
                "Name: declares summary Sum, which is not applicable to data kind Text"
            }, messages);
        }

        [Fact]
        public void VisibleWhen_ItselfOrUnknown()
        {
            var messages = DomainConventions.ValidateType(typeof(CvVisibleWhenItself)).Select(v => $"{v.Path}: {v.Message}");

            Assert.Equal(new[]
            {
                "A: [VisibleWhen] names the property itself",
                "B: [VisibleWhen] names Nope, which is not an instance property of the entity"
            }, messages);
        }

        [Fact]
        public void Enum_FlagsWithUndeclaredBits_ThroughValidateType()
        {
            Assert.Equal(": is [Flags], but bits 0x2 are only in combined values: declare each bit as a value of its own",
                Single(typeof(MdBadFlags)));
            Assert.Empty(DomainConventions.ValidateType(typeof(MdRights)));
            Assert.Throws<ArgumentException>(() => DomainConventions.ValidateEnum(typeof(MdInvoice)));
        }

        [Fact]
        public void MethodShape_HiddenWithNew_Violation_OverrideOverloadAndOtherArityNot()
        {
            Assert.Equal("Close: hides CvMethodBase.Close with new: rename it, or override a virtual method",
                Single(typeof(CvMethodHider)));
        }

        [Fact]
        public void MethodShape_HiddenInAMiddleClass_NamesTheDeclarer()
        {
            Assert.Equal("Load: hides CvMethodBase.Load with new (declared by CvMethodMiddle): rename it, or override a " +
                "virtual method", Single(typeof(CvMethodLeaf)));
        }

        [Fact]
        public void MethodShape_GenericMethodOfTheSameArity_Hides()
        {
            Assert.Equal("Convert: hides CvMethodBase.Convert with new: rename it, or override a virtual method",
                Single(typeof(CvGenericHider)));
        }

        [Fact]
        public void MethodShape_FrameworkAndObjectMethods_Count()
        {
            Assert.Equal("Delete: hides DomainObject`1.Delete with new: rename it, or override a virtual method",
                Single(typeof(CvFrameworkHider)));
            Assert.Equal("ToString: hides Object.ToString with new: rename it, or override a virtual method",
                Single(typeof(CvObjectHider)));
        }

        [Fact]
        public void MethodShape_InterfaceRedeclaringABaseMethod_Violation()
        {
            Assert.Equal("Run: hides ICvMethods0.Run with new: rename it, or override a virtual method",
                Single(typeof(ICvMethods1)));
        }

        [Fact]
        public void PropertyRule_RelatedPropertiesUnknownOrItself_Violations()
        {
            var messages = DomainConventions.ValidateType(typeof(CvRelatedProperties)).Select(v => $"{v.Path}: {v.Message}");

            Assert.Equal(new[]
            {
                "Self: [Required] names related property Nope, which is not a property of the type with metadata",
                "Self: [Required] names the property itself as the related property"
            }, messages);
        }
    }
}
