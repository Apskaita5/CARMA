using System;
using System.Collections.Generic;
using A5Soft.CARMA.Application.Time;
using A5Soft.CARMA.Domain;
using A5Soft.CARMA.Domain.Metadata;
using A5Soft.CARMA.Domain.Rules;

namespace A5Soft.CARMA.Application.Conventions.Rules
{
    /// <summary>
    /// The domain context of the samples: the app's metadata, no validation rules (the samples are not valid data,
    /// and are never checked).
    /// </summary>
    internal sealed class SampleContext : IDomainContext, IValidationEngineProvider
    {
        public SampleContext(IMetadataProvider metadata)
        {
            MetadataProvider = metadata ?? throw new ArgumentNullException(nameof(metadata));
        }

        public IMetadataProvider MetadataProvider { get; }

        public IValidationEngineProvider ValidationProvider => this;

        public BindingMode BindingMode => BindingMode.WinForms;

        // the samples are never validated: the time only fills what a constructor may stamp
        public IClock Clock { get; } = new DefaultClock();

        public IValidationEngine GetValidationEngine(Type entityType)
            => new NoRulesEngine(MetadataProvider.GetEntityMetadata(entityType));

        public IValidationEngine GetValidationEngine<T>() where T : class => GetValidationEngine(typeof(T));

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

            public bool EntityValidationDependsOn(string propName) => false;

            public HashSet<string> GetDependentPropertyNames(string propName) => new HashSet<string>();

            public IPropertyConstraints GetPropertyConstraints(string propName) => null;

            public IPropertyConstraints GetPropertyConstraints(object instance, string propName) => null;
        }
    }
}
