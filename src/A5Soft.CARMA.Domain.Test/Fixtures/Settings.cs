using System;

namespace A5Soft.CARMA.Domain.Tests.Fixtures
{
    /// <summary>
    /// A domain singleton with a DTO (an id-less object).
    /// </summary>
    public sealed class Settings : DomainObject<Settings, Settings.Dto>
    {
        private string _title;

        public Settings(IDomainContext context) : base(context) { }

        public Settings(Dto dto, IDomainContext context) : base(dto, context)
        {
            _title = dto.Title;
        }

        public string Title
        {
            get => _title;
            set => SetPropertyValue(ref _title, value);
        }

        public void Clean() => MarkClean();

        public override Dto ToDto() => new Dto(this);

        [Serializable]
        public sealed class Dto : DomainObjectDto<Settings>
        {
            public Dto() { }

            public Dto(Settings settings) : base(settings)
            {
                Title = settings._title;
            }

            public string Title { get; set; }

            public override Settings ToEntity(IDomainContext context) => new Settings(this, context);
        }
    }
}
