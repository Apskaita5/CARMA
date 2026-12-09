using System.Linq;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures.ConventionRules;
using A5Soft.CARMA.Domain.Tests.Infrastructure;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class DomainObjectShapeRuleTests
    {
        private static ConventionReport Run(params System.Type[] types) => ConventionRun.Run(CarmaRules.DomainObjectShape, types);

        [Fact]
        public void Serializable_Error()
        {
            Assert.Equal(new[] { "CvSerializable.: is [Serializable]: a domain object is never serialized; its DTO is " +
                "[Carma.DomainObjectShape, Error]" }, ConventionRun.Describe(Run(typeof(CvSerializable))));
        }

        [Fact]
        public void PublicField_Error()
        {
            Assert.Equal("is a public field: a domain object's state is held in private fields behind tracked properties",
                Run(typeof(CvPublicField)).Single().Message);
        }

        [Fact]
        public void SettableAutoProperty_Error_PrivateSetterNot()
        {
            var violation = Run(typeof(CvAutoProperty)).Single();

            Assert.Equal(nameof(CvAutoProperty.Name), violation.Path);
            Assert.Equal("is an auto-property with a settable accessor: its changes are not tracked (use a backing field " +
                "and a value setter)", violation.Message);
        }

        [Fact]
        public void WrongTypeArgument_Error()
        {
            Assert.Equal("derives from DomainObject<CvOtherShape>, but its type argument must be the type itself",
                Run(typeof(CvWrongArgument)).Single().Message);
            Assert.Empty(Run(typeof(CvOtherShape)));
        }

        [Fact]
        public void MissingDtoConstructor_Error()
        {
            Assert.Equal("has no constructor (Dto, IDomainContext): its DTO cannot be turned back into it",
                Run(typeof(CvNoDtoConstructor)).Single().Message);
        }

        [Fact]
        public void DtoWithoutParameterlessOrSerializationConstructor_Error()
        {
            Assert.Contains(Run(typeof(CvBadDto)), v => v.Message == "its DTO Dto has neither a public parameterless " +
                "constructor nor a [SerializationConstructor]: it cannot be deserialized");
        }

        [Fact]
        public void DtoWithoutAConstructorTakingTheObject_Error()
        {
            var report = Run(typeof(CvBadDto));

            Assert.Equal(2, report.Count);
            Assert.Contains(report, v => v.Message == "its DTO Dto has no constructor taking the domain object (CvBadDto), " +
                "which ToDto calls" && v.Path == "Dto");
        }
    }
}
