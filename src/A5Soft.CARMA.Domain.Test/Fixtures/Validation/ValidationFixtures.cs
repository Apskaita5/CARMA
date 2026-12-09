using System;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Rules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;
using A5Soft.CARMA.Domain.Tests.Fixtures.Metadata;

namespace A5Soft.CARMA.Domain.Tests.Fixtures.Validation
{
    // ---- entity rules: the period's dates in order; a rule that reports on any change

    public interface IPeriodOrderRule : IValidationRule { }

    public interface IAnyChangeRule : IValidationRule { }

    public interface IPeriodInterface
    {
        DateTime From { get; }

        DateTime To { get; }
    }

    public sealed class PeriodOrderAttribute : EntityValidationAttribute
    {
        public PeriodOrderAttribute(RuleSeverity severity = RuleSeverity.Error) : base(typeof(IPeriodOrderRule), severity) { }
    }

    public sealed class AnyChangeAttribute : EntityValidationAttribute
    {
        public AnyChangeAttribute() : base(typeof(IAnyChangeRule), RuleSeverity.Warning) { }
    }

    /// <summary>
    /// Broken when From is after To; counts its runs. Property: the property its result names (none by default).
    /// </summary>
    public sealed class PeriodOrderRule : EntityValidationRuleBase<PeriodOrderAttribute, IPeriodInterface>, IPeriodOrderRule
    {
        public int Runs { get; private set; }

        public string Property { get; set; }

        protected override BrokenRule GetValidationResult(IPeriodInterface instance, IEntityMetadata entityMetadata,
            PeriodOrderAttribute ruleMetadata)
        {
            Runs++;
            return instance.From > instance.To
                ? new BrokenRule(GetType().FullName, Property, "From after To", ruleMetadata.Severity)
                : null;
        }
    }

    /// <summary>
    /// Never broken; counts its runs.
    /// </summary>
    public sealed class AnyChangeRule : EntityValidationRuleBase<AnyChangeAttribute, object>, IAnyChangeRule
    {
        public int Runs { get; private set; }

        protected override BrokenRule GetValidationResult(object instance, IEntityMetadata entityMetadata,
            AnyChangeAttribute ruleMetadata)
        {
            Runs++;
            return null;
        }
    }

    /// <summary>
    /// A period of dates with a check switch, a warning on the note and a property without metadata.
    /// </summary>
    public abstract class VdPeriodBase<T> : DomainObject<T>, IPeriodInterface where T : VdPeriodBase<T>
    {
        private DateTime _from = new DateTime(2026, 1, 1);
        private DateTime _to = new DateTime(2026, 12, 31);
        private string _note = "note";
        private bool _check = true;
        private string _secret;

        protected VdPeriodBase(IDomainContext context) : base(context) { }

        protected VdPeriodBase(T source) : base(source)
        {
            _from = source.From;
            _to = source.To;
            _note = source.Note;
            _check = source.Check;
        }

        public DateTime From
        {
            get => _from;
            set => SetPropertyValue(ref _from, value);
        }

        public DateTime To
        {
            get => _to;
            set => SetPropertyValue(ref _to, value);
        }

        [Required(RuleSeverity.Warning)]
        public string Note
        {
            get => _note;
            set => SetPropertyValue(ref _note, value);
        }

        public bool Check
        {
            get => _check;
            set => SetPropertyValue(ref _check, value);
        }

        private string Secret => _secret;

        public void SetSecret(string value)
        {
            _secret = value;
            PropertyHasChanged(nameof(Secret));
        }

        public void Changed(string propertyName) => PropertyHasChanged(propertyName);
    }

    /// <summary>
    /// An entity rule without related properties: depends on any property.
    /// </summary>
    [PeriodOrder]
    public sealed class VdAnyPeriod : VdPeriodBase<VdAnyPeriod>
    {
        public VdAnyPeriod(IDomainContext context) : base(context) { }

        public VdAnyPeriod(VdAnyPeriod source) : base(source) { }
    }

    [PeriodOrder(RelatedProperties = new[] { nameof(From) })]
    public sealed class VdRelatedPeriod : VdPeriodBase<VdRelatedPeriod>
    {
        public VdRelatedPeriod(IDomainContext context) : base(context) { }
    }

    [PeriodOrder(RelatedProperties = new[] { nameof(From) }, EnabledProperty = nameof(Check))]
    public sealed class VdEnabledPeriod : VdPeriodBase<VdEnabledPeriod>
    {
        public VdEnabledPeriod(IDomainContext context) : base(context) { }
    }

    [PeriodOrder(RelatedProperties = new[] { nameof(From) })]
    [AnyChange]
    public sealed class VdMixedPeriod : VdPeriodBase<VdMixedPeriod>
    {
        public VdMixedPeriod(IDomainContext context) : base(context) { }
    }

    [PeriodOrder(RelatedProperties = new[] { "Unknown" })]
    public sealed class VdBadRelatedPeriod : VdPeriodBase<VdBadRelatedPeriod>
    {
        public VdBadRelatedPeriod(IDomainContext context) : base(context) { }
    }

    /// <summary>
    /// A period as a POCO, for engine calls.
    /// </summary>
    [PeriodOrder]
    public sealed class VdPocoPeriod : IPeriodInterface
    {
        public DateTime From { get; set; } = new DateTime(2026, 1, 1);

        public DateTime To { get; set; } = new DateTime(2026, 12, 31);
    }

    // ---- property rules reporting the wrong property; a rule counting its calls

    public interface IReportingRule : IValidationRule { }

    public sealed class ReportingAttribute : PropertyValidationAttribute
    {
        public ReportingAttribute() : base(typeof(IReportingRule), RuleSeverity.Error) { }
    }

    /// <summary>
    /// Always broken, reporting the property set here (null: none).
    /// </summary>
    public sealed class ReportingRule : IReportingRule
    {
        public string Property { get; set; }

        public BrokenRule GetValidationResult(IValidationContext context)
            => new BrokenRule(GetType().FullName, Property, "reported", RuleSeverity.Error);
    }

    public interface ICountingRule : IValidationRule { }

    public sealed class CountingAttribute : PropertyValidationAttribute
    {
        public CountingAttribute() : base(typeof(ICountingRule), RuleSeverity.Error) { }
    }

    /// <summary>
    /// Never broken: counts the values it is given.
    /// </summary>
    public sealed class CountingRule : PropertyValidationRuleBase<CountingAttribute>, ICountingRule
    {
        public int Calls { get; private set; }

        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, CountingAttribute ruleMetadata)
        {
            Calls++;
            return null;
        }
    }

    public sealed class VdReporting
    {
        [Reporting]
        public string Name { get; set; }

        public string Other { get; set; }
    }

    public sealed class VdCounting
    {
        [Counting]
        public string Name { get; set; }
    }

    // ---- POCOs for the engine

    public sealed class VdPoco
    {
        [Required]
        public string Name { get; set; }

        public int Min { get; set; }

        [GreaterThan(nameof(Min))]
        public int Max { get; set; }

        public bool CheckCode { get; set; }

        [Required(EnabledProperty = nameof(CheckCode))]
        public string Code { get; set; }

        [Required(EnabledProperty = nameof(CheckCode), EnabledInversed = true)]
        public string Alias { get; set; }

        [Required(RuleSeverity.Warning)]
        public string Remark { get; set; }
    }

    public sealed class VdUnknownRelated
    {
        [Required(RelatedProperties = new[] { "Nope" })]
        public string Name { get; set; }
    }

    public sealed class VdMaxLength
    {
        [MaxLength(5)]
        public string Code { get; set; }
    }

    public interface IVdNamed
    {
        [MinLength(3)]
        string Title { get; set; }
    }

    public class VdPocoBase
    {
        [MaxLength(5)]
        public string Code { get; set; }
    }

    public sealed class VdPocoDerived : VdPocoBase, IVdNamed
    {
        [Required]
        public string Name { get; set; }

        public string Title { get; set; }
    }

    public struct VdStruct
    {
        public string Name { get; set; }
    }

    // ---- constraints and allowed values

    public interface IVdRightsAllowedRule : IAllowedValuesRule { }

    public sealed class VdRightsAllowedAttribute : PropertyValidationAttribute
    {
        public VdRightsAllowedAttribute(MdRights disallowed, RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IVdRightsAllowedRule), severity)
        {
            Disallowed = disallowed;
        }

        public MdRights Disallowed { get; }
    }

    public sealed class VdRightsAllowedRule : EnumAllowedValuesRuleBase<MdRights, VdRightsAllowedAttribute>,
        IVdRightsAllowedRule
    {
        protected override bool IsAllowed(object instance, MdRights candidate, VdRightsAllowedAttribute metadata)
            => (candidate & metadata.Disallowed) == 0;

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string candidateDescription)
            => $"Allowed:{localizedPropName}:{candidateDescription}";
    }

    public interface IVdCustomerAllowedRule : IAllowedValuesRule { }

    public sealed class VdCustomerAllowedAttribute : PropertyValidationAttribute
    {
        public VdCustomerAllowedAttribute(RuleSeverity severity = RuleSeverity.Error)
            : base(typeof(IVdCustomerAllowedRule), severity) { }

        public string DisallowedPrefix { get; set; } = "X";
    }

    /// <summary>
    /// A customer whose name starts with the disallowed prefix is not allowed.
    /// </summary>
    public sealed class VdCustomerAllowedRule : LookupAllowedValuesRuleBase<CustomerLookup, VdCustomerAllowedAttribute>,
        IVdCustomerAllowedRule
    {
        protected override bool IsAllowed(object instance, CustomerLookup candidate, VdCustomerAllowedAttribute metadata)
            => !(candidate.Name ?? string.Empty).StartsWith(metadata.DisallowedPrefix, StringComparison.Ordinal);

        protected override string GetLocalizedErrorMessageFor(string localizedPropName, string candidateDescription)
            => $"Allowed:{localizedPropName}:{candidateDescription}";
    }

    public sealed class VdConstraints
    {
        [Required]
        public string Name { get; set; }

        [Required(RuleSeverity.Warning)]
        public string Note { get; set; }

        [MaxLength(10)]
        [MinLength(2)]
        public string Code { get; set; }

        [MinValue(1)]
        [MaxValue(99.5)]
        public decimal Qty { get; set; }

        [FileExtension(FileType.Pdf, FileType.Png)]
        public string FileName { get; set; }

        [MaxFileSize(2)]
        public long FileSize { get; set; }

        public bool Strict { get; set; }

        [MaxLength(3, EnabledProperty = nameof(Strict))]
        public string Short { get; set; }

        [VdRightsAllowed(MdRights.Admin)]
        [VdRightsAllowed(MdRights.Write, RuleSeverity.Warning)]
        public MdRights Rights { get; set; }

        [VdCustomerAllowed]
        [VdCustomerAllowed(RuleSeverity.Warning, DisallowedPrefix = "W")]
        public CustomerLookup Customer { get; set; }

        [VdRightsAllowed(MdRights.Admin, EnabledProperty = nameof(Strict))]
        public MdRights StrictRights { get; set; }

        public string Free { get; set; }
    }

    public sealed class VdEnabledNotBool
    {
        public int Level { get; set; }

        [Required(EnabledProperty = nameof(Level))]
        public string Name { get; set; }
    }

    public sealed class VdEnabledNoMetadata
    {
        [A5Soft.CARMA.Domain.Metadata.DataAnnotations.IgnorePropertyMetadata]
        public bool Hidden { get; set; }

        [Required(EnabledProperty = nameof(Hidden))]
        public string Name { get; set; }
    }

    // ---- domain objects for the broken rules manager

    public sealed class VdRange : DomainObject<VdRange>
    {
        private int _min;
        private int _max = 10;
        private string _name = "range";
        private string _hint = "hint";
        private string _info = "info";

        public VdRange(IDomainContext context) : base(context) { }

        public VdRange(VdRange source) : base(source)
        {
            _min = source._min;
            _max = source._max;
            _name = source._name;
            _hint = source._hint;
            _info = source._info;
        }

        public int Min
        {
            get => _min;
            set => SetPropertyValue(ref _min, value);
        }

        [GreaterThan(nameof(Min))]
        public int Max
        {
            get => _max;
            set => SetPropertyValue(ref _max, value);
        }

        [Required]
        public string Name
        {
            get => _name;
            set => SetPropertyValue(ref _name, value);
        }

        [Required(RuleSeverity.Warning)]
        public string Hint
        {
            get => _hint;
            set => SetPropertyValue(ref _hint, value);
        }

        [Required(RuleSeverity.Information)]
        public string Info
        {
            get => _info;
            set => SetPropertyValue(ref _info, value);
        }

        public void Changed(string propertyName) => PropertyHasChanged(propertyName);
    }

    /// <summary>
    /// Counts the runs of the item count rule.
    /// </summary>
    public sealed class CountingItemCountRule : ItemCountRuleBase
    {
        public int Runs { get; private set; }

        protected override string GetErrorDescription(object instance, object value, IEntityMetadata entityMetadata,
            IPropertyMetadata propertyMetadata, IItemCountRuleMetadata ruleMetadata)
        {
            Runs++;
            return base.GetErrorDescription(instance, value, entityMetadata, propertyMetadata, ruleMetadata);
        }

        protected override string GetTooFewLocalizedErrorMessageFor(string localizedPropName, int minCount)
            => $"ItemCount.TooFew:{localizedPropName}:{minCount}";

        protected override string GetTooManyLocalizedErrorMessageFor(string localizedPropName, int maxCount)
            => $"ItemCount.TooMany:{localizedPropName}:{maxCount}";
    }

    /// <summary>
    /// A basket of lines: one or two.
    /// </summary>
    public sealed class VdBasket : DomainObject<VdBasket>
    {
        [ChildField(nameof(Lines))]
        private DomainBindingList<OrderLine> _lines;

        public VdBasket(IDomainContext context) : base(context)
        {
            _lines = new DomainBindingList<OrderLine>(this, nameof(Lines), context);
            RegisterCurrentChildValues();
        }

        [ItemCount(1, 2)]
        public DomainBindingList<OrderLine> Lines => _lines;
    }
}
