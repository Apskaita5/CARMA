using System;
using System.Collections.Generic;
using System.Linq;
using A5Soft.CARMA.Domain.Files;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Rules.DataAnnotations.CommonRules.RuleMethods;

namespace A5Soft.CARMA.Domain.Rules.DataAnnotations
{
    /// <summary>
    /// Default implementation of <see cref="IPropertyConstraints"/>: a snapshot of the constraints of a property,
    /// optionally bound to an instance (with the enabled state of its rules at creation). Without an instance there
    /// are no candidate rules, so every candidate is allowed.
    /// </summary>
    internal sealed class PropertyConstraints : IPropertyConstraints
    {
        private static readonly IReadOnlyList<CandidateRule> _noRules = Array.Empty<CandidateRule>();

        private readonly IPropertyMetadata _property;
        private readonly bool _isBound;
        private readonly IReadOnlyList<CandidateRule> _errorRules;
        private readonly IReadOnlyList<CandidateRule> _otherRules;


        internal PropertyConstraints(IPropertyMetadata property, PropertyConstraintsBuilder limits, bool isBound,
            bool hasAllowedValues, IReadOnlyList<CandidateRule> candidateRules, IReadOnlyCollection<string> dependOn)
        {
            _property = property ?? throw new ArgumentNullException(nameof(property));
            if (null == limits) throw new ArgumentNullException(nameof(limits));

            PropertyName = property.Name;
            IsRequired = limits.IsRequired;
            MinLength = limits.MinLength;
            MaxLength = limits.MaxLength;
            MinValue = limits.MinValue;
            MaxValue = limits.MaxValue;
            AllowedFileTypes = limits.AllowedFileTypes;
            MaxFileSizeMB = limits.MaxFileSizeMB;

            _isBound = isBound;
            HasAllowedValues = hasAllowedValues;
            AllowedValuesDependOn = dependOn ?? Array.Empty<string>();

            var rules = candidateRules ?? _noRules;
            _errorRules = rules.Where(r => r.Context.RuleMetadata.Severity == RuleSeverity.Error).ToList();
            _otherRules = rules.Where(r => r.Context.RuleMetadata.Severity != RuleSeverity.Error).ToList();
        }


        public string PropertyName { get; }

        public bool IsRequired { get; }

        public int? MinLength { get; }

        public int? MaxLength { get; }

        public double? MinValue { get; }

        public double? MaxValue { get; }

        public IReadOnlyList<FileType> AllowedFileTypes { get; }

        public int? MaxFileSizeMB { get; }

        public bool HasAllowedValues { get; }

        public IReadOnlyCollection<string> AllowedValuesDependOn { get; }


        public bool IsCandidateAllowed(object candidate)
        {
            if (null == candidate) return true;

            for (var i = 0; i < _errorRules.Count; i++)
            {
                var rule = _errorRules[i];
                if (!rule.Rule.IsCandidateAllowed(rule.Context, candidate)) return false;
            }
            return true;
        }

        public IReadOnlyList<BrokenRule> GetCandidateIssues(object candidate)
        {
            if (null == candidate || _otherRules.Count < 1) return Array.Empty<BrokenRule>();

            return _otherRules.Select(r => r.Rule.ValidateCandidate(r.Context, candidate))
                .Where(r => null != r).ToList();
        }

        public IReadOnlyList<T> FilterCandidates<T>(IEnumerable<T> candidates, object currentValue)
        {
            if (null == candidates) throw new ArgumentNullException(nameof(candidates));
            if (null != _property.EnumMetadata) throw new InvalidOperationException(
                $"Property {PropertyName} is an enum: use {nameof(GetEnumCandidates)}.");

            var result = new List<T>();
            var currentFound = null == currentValue;
            foreach (var candidate in candidates)
            {
                var isCurrent = !currentFound && Equals(candidate, currentValue);
                if (isCurrent)
                {
                    currentFound = true;
                    result.Add(candidate);
                }
                else if (IsCandidateAllowed(candidate)) result.Add(candidate);
            }

            if (!currentFound && currentValue is T current) result.Add(current);

            return result;
        }

        public IReadOnlyList<IEnumValueMetadata> GetEnumCandidates(object currentValue)
        {
            var enumMetadata = _property.EnumMetadata ?? throw new InvalidOperationException(
                $"Property {PropertyName} is not an enum.");

            var current = new HashSet<long>(enumMetadata.GetSetFlags(currentValue).Select(v => v.RawValue));

            return enumMetadata.Values
                .Where(v => !enumMetadata.IsFlags || v.IsSingleBit)        // no zero, no composites
                .GroupBy(v => v.RawValue).Select(g => g.First())          // aliases: first in display order
                .Where(v => current.Contains(v.RawValue) || (!v.IsObsolete && IsCandidateAllowed(v.Value)))
                .ToList();
        }


        /// <summary>
        /// An allowed values rule with its validation context for the bound instance.
        /// </summary>
        internal readonly struct CandidateRule
        {
            public CandidateRule(IAllowedValuesRule rule, IValidationContext context)
            {
                Rule = rule;
                Context = context;
            }

            public IAllowedValuesRule Rule { get; }

            public IValidationContext Context { get; }
        }
    }
}
