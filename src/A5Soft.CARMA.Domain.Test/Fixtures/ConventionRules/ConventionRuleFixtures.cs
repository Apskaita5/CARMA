using System;
using System.Collections.Generic;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules
{
    // ---- DomainMetadataHints

    public enum CvKind { A, B }

    public sealed class CvNeverFailing : IDomainObject
    {
        [Required] public bool Flag { get; set; }
        [Required] public CvKind Kind { get; set; }
        [Required] public Guid Plain { get; set; }
        [Required] public TimeSpan Span { get; set; }
        [Required] public DateTimeOffset Stamp { get; set; }
        [Required] public char Letter { get; set; }
        [Required(IsKeyReference = true)] public Guid Key { get; set; }
        [Required] public bool? MaybeFlag { get; set; }
    }

    public interface ICvLimited
    {
        [MaxLength(10)] string Code { get; }
    }

    public sealed class CvRedeclared : ICvLimited, IDomainObject
    {
        [MaxLength(10)] public string Code { get; set; }

        [Validation.VdRightsAllowed(Metadata.MdRights.Admin)]
        [Validation.VdRightsAllowed(Metadata.MdRights.Write)]
        public Metadata.MdRights Rights { get; set; }

        [MethodDescription("Invoice.Approve")]
        private void Hidden() { }

        [MethodDescription("Invoice.Approve")]
        public static void Shared() { }

        [MethodDescription("Invoice.Approve")]
        public void Approve() { }
    }

    // ---- RulesImplemented

    public interface ICvUnimplementedRule : IValidationRule { }

    public interface ICvUnimplementedEntityRule : IValidationRule { }

    public sealed class CvUnimplementedAttribute : PropertyValidationAttribute
    {
        public CvUnimplementedAttribute() : base(typeof(ICvUnimplementedRule), RuleSeverity.Error) { }
    }

    public sealed class CvUnimplementedEntityAttribute : EntityValidationAttribute
    {
        public CvUnimplementedEntityAttribute() : base(typeof(ICvUnimplementedEntityRule), RuleSeverity.Error) { }
    }

    public sealed class CvUsesUnimplemented : IDomainObject
    {
        [CvUnimplemented] public string A { get; set; }

        [CvUnimplemented] public string B { get; set; }
    }

    [CvUnimplementedEntity]
    public sealed class CvUsesUnimplementedEntity : IDomainObject { }

    public sealed class CvUsesRequired : IDomainObject
    {
        [Required] public string A { get; set; }
    }

    public sealed class CvSuppressedUnimplemented : IDomainObject
    {
        [CvUnimplemented]
        [SuppressConvention(CarmaRules.RulesImplemented, "implemented by the host")]
        public string A { get; set; }
    }

    // ---- StatelessRules

    public sealed class CvStatefulRule : IValidationRule
    {
        private int _count;

        public BrokenRule GetValidationResult(IValidationContext context)
        {
            _count++;
            return null;
        }
    }

    public sealed class CvStaticStateRule : IValidationRule
    {
        private static int _calls;

        public BrokenRule GetValidationResult(IValidationContext context)
        {
            _calls++;
            return null;
        }
    }

    public sealed class CvReadonlyRule : IValidationRule
    {
        private readonly string _name = "name";
        private const int Limit = 3;

        public BrokenRule GetValidationResult(IValidationContext context) => null;

        public override string ToString() => _name + Limit;
    }

    public sealed class CvAutoPropertyRule : IValidationRule
    {
        public int Runs { get; private set; }

        public BrokenRule GetValidationResult(IValidationContext context)
        {
            Runs++;
            return null;
        }
    }

    public abstract class CvRuleBase : IValidationRule
    {
        protected int Counter;

        public BrokenRule GetValidationResult(IValidationContext context) => null;
    }

    public sealed class CvDerivedRule : CvRuleBase { }

    /// <summary>
    /// The framework base's fields are the framework's: only the app's count.
    /// </summary>
    public sealed class CvCleanRequiredRule : RequiredRuleBase
    {
        protected override string GetLocalizedErrorMessageFor(string localizedPropName) => localizedPropName;
    }

    public sealed class CvSuppressedStateRule : IValidationRule
    {
        [SuppressConvention(CarmaRules.StatelessRules, "a thread-safe cache of compiled patterns")]
        private Dictionary<string, string> _cache;

        public BrokenRule GetValidationResult(IValidationContext context) => null;

        public override string ToString() => _cache?.Count.ToString();
    }

    // ---- UnboundedText

    public sealed class CvTexts : DomainObject<CvTexts>
    {
        private string _free;
        private string _limited;
        private string _exact;
        private string _notes;
        private string _calculated = "x";

        public CvTexts(IDomainContext context) : base(context) { }

        public string Free
        {
            get => _free;
            set => SetPropertyValue(ref _free, value);
        }

        [MaxLength(10)]
        public string Limited
        {
            get => _limited;
            set => SetPropertyValue(ref _limited, value);
        }

        [ExactLength(4)]
        public string Exact
        {
            get => _exact;
            set => SetPropertyValue(ref _exact, value);
        }

        [DataKind(DataKind.MultilineText)]
        public string Notes
        {
            get => _notes;
            set => SetPropertyValue(ref _notes, value);
        }

        public string Calculated => _calculated;
    }

    public sealed class CvPocoText
    {
        public string Free { get; set; }
    }

    // ---- NoStaticDomainState

    public sealed class CvStatic : DomainObject<CvStatic>
    {
        private static int _counter;
        private static readonly List<int> Cache = new List<int>();
        private static readonly string Prefix = "p";
        private const string Name = "n";

        public CvStatic(IDomainContext context) : base(context) { }

        public override string ToString() => Prefix + Name + _counter + Cache.Count;
    }

    public sealed class CvStaticSuppressed : DomainObject<CvStaticSuppressed>
    {
        [SuppressConvention(CarmaRules.NoStaticDomainState, "read once at startup")]
        private static int _counter;

        public CvStaticSuppressed(IDomainContext context) : base(context) { }

        public override string ToString() => _counter.ToString();
    }

    // ---- DomainObjectShape

    [Serializable]
    public sealed class CvSerializable : DomainObject<CvSerializable>
    {
        public CvSerializable(IDomainContext context) : base(context) { }
    }

    public sealed class CvPublicField : DomainObject<CvPublicField>
    {
        public string Name;

        public CvPublicField(IDomainContext context) : base(context) { }
    }

    public sealed class CvAutoProperty : DomainObject<CvAutoProperty>
    {
        public CvAutoProperty(IDomainContext context) : base(context) { }

        public string Name { get; set; }

        public string Fixed { get; private set; }
    }

    public sealed class CvOtherShape : DomainObject<CvOtherShape>
    {
        public CvOtherShape(IDomainContext context) : base(context) { }
    }

    public sealed class CvWrongArgument : DomainObject<CvOtherShape>
    {
        public CvWrongArgument(IDomainContext context) : base(context) { }
    }

    public sealed class CvNoDtoConstructor : DomainObject<CvNoDtoConstructor, CvNoDtoConstructor.Dto>
    {
        public CvNoDtoConstructor(IDomainContext context) : base(context) { }

        public override Dto ToDto() => new Dto(this);

        [Serializable]
        public sealed class Dto : DomainObjectDto<CvNoDtoConstructor>
        {
            public Dto() { }

            public Dto(CvNoDtoConstructor source) : base(source) { }

            public override CvNoDtoConstructor ToEntity(IDomainContext context) => new CvNoDtoConstructor(context);
        }
    }

    public sealed class CvBadDto : DomainObject<CvBadDto, CvBadDto.Dto>
    {
        public CvBadDto(IDomainContext context) : base(context) { }

        public CvBadDto(Dto dto, IDomainContext context) : base(dto, context) { }

        public override Dto ToDto() => new Dto("x");

        [Serializable]
        public sealed class Dto : DomainObjectDto<CvBadDto>
        {
            public Dto(string name) => Name = name;

            public string Name { get; }

            public override CvBadDto ToEntity(IDomainContext context) => new CvBadDto(this, context);
        }
    }

    // ---- TrackedSetters

    public abstract class CvSetters<T> : DomainObject<T> where T : CvSetters<T>
    {
        protected CvSetters(IDomainContext context) : base(context) { }

        public abstract string Abstract { get; set; }
    }

    public sealed class CvSetterFixtures : CvSetters<CvSetterFixtures>
    {
        private string _untracked;
        private string _named;
        private string _first;
        private string _second;
        private string _helped;
        private string _abstract;
        private CustomerLookup _customer;
        [ChildField(nameof(Address))]
        private Address _address;

        public CvSetterFixtures(IDomainContext context) : base(context) { }

        public string Untracked
        {
            get => _untracked;
            set => _untracked = value;
        }

        public string Named
        {
            get => _named;
            set => SetPropertyValue(ref _named, value, propertyName: "Other");
        }

        public string First
        {
            get => _first;
            set => SetPropertyValue(ref _second, value);
        }

        public string Second => _second;

        public Address Address
        {
            get => _address;
            set
            {
                _address = value;
                PropertyHasChanged(nameof(Address));
            }
        }

        public CustomerLookup Customer
        {
            get => _customer;
            set => SetObjectPropertyValue(ref _customer, value);
        }

        public string Helped
        {
            get => _helped;
            set => Apply(value);
        }

        public override string Abstract
        {
            get => _abstract;
            set => SetPropertyValue(ref _abstract, value);
        }

        private void Apply(string value) => SetPropertyValue(ref _helped, value, propertyName: nameof(Helped));
    }

    // ---- engine around the rules

    /// <summary>
    /// A rule an app adds through the options: reports every checked type named "CvCorrect".
    /// </summary>
    public sealed class CvCustomRule : IConventionRule
    {
        public string Name => "App.Custom";

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Warning;

        public void Check(ConventionContext context)
        {
            foreach (var type in context.Types)
                if (type == typeof(CvCorrect)) context.Report(this, type, string.Empty, "is checked by the app");
        }
    }

    public sealed class CvDuplicateNameRule : IConventionRule
    {
        public string Name => CarmaRules.DomainMetadata;

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context) { }
    }

    /// <summary>
    /// A rule found in the checked assembly by its attribute.
    /// </summary>
    [ConventionRule]
    public sealed class CvDeclaredRule : IConventionRule
    {
        public string Name => "App.Declared";

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Warning;

        public void Check(ConventionContext context) { }
    }

    /// <summary>
    /// A rule that throws: reported as a failure of the rule.
    /// </summary>
    public sealed class CvThrowingRule : IConventionRule
    {
        public string Name => "App.Throwing";

        public ConventionScope Scope => ConventionScope.UnitTest;

        public ConventionSeverity Severity => ConventionSeverity.Error;

        public void Check(ConventionContext context) => throw new InvalidOperationException("broken rule");
    }

    // ---- suppressions

    [SuppressConvention(CarmaRules.UnboundedText, "free text by design")]
    public sealed class CvSuppressedOnType : DomainObject<CvSuppressedOnType>
    {
        private string _free;

        public CvSuppressedOnType(IDomainContext context) : base(context) { }

        public string Free
        {
            get => _free;
            set => SetPropertyValue(ref _free, value);
        }
    }

    public sealed class CvSuppressedOnMember : DomainObject<CvSuppressedOnMember>
    {
        private string _free;

        public CvSuppressedOnMember(IDomainContext context) : base(context) { }

        [SuppressConvention(CarmaRules.UnboundedText, "a note of any length")]
        public string Free
        {
            get => _free;
            set => SetPropertyValue(ref _free, value);
        }
    }

    [SuppressConvention(CarmaRules.UnboundedText, "declared by the base")]
    public abstract class CvSuppressingBase<T> : DomainObject<T> where T : CvSuppressingBase<T>
    {
        private string _inherited;

        protected CvSuppressingBase(IDomainContext context) : base(context) { }

        public string Inherited
        {
            get => _inherited;
            set => SetPropertyValue(ref _inherited, value);
        }
    }

    public sealed class CvSuppressedViaBase : CvSuppressingBase<CvSuppressedViaBase>
    {
        public CvSuppressedViaBase(IDomainContext context) : base(context) { }
    }

    public sealed class CvSuppressionMisuse : DomainObject<CvSuppressionMisuse>
    {
        private string _free;
        private string _limited;

        public CvSuppressionMisuse(IDomainContext context) : base(context) { }

        [SuppressConvention(CarmaRules.UnboundedText, " ")]
        public string Free
        {
            get => _free;
            set => SetPropertyValue(ref _free, value);
        }

        [SuppressConvention("App.NoSuchRule", "a typo")]
        [SuppressConvention(CarmaRules.UnboundedText, "nothing to suppress: it is limited")]
        [MaxLength(5)]
        public string Limited
        {
            get => _limited;
            set => SetPropertyValue(ref _limited, value);
        }
    }
}
