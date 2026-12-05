using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using A5Soft.CARMA.Domain.Conventions;
using A5Soft.CARMA.Domain.Tests.Fixtures;
using Xunit;

namespace A5Soft.CARMA.Domain.Tests.Conventions
{
    public class ChildFieldsConventionTests
    {
        // the ChildFields rule alone, over the type given, in the scope given (unit tests read IL; startup does not)
        private static List<ConventionViolation> Check(Type type, ConventionScope scope = ConventionScope.UnitTest)
        {
            var context = new ScopedContext(new[] { type }, scope);
            var rule = DomainConventions.Rules.Single(r => r.Name == CarmaRules.ChildFields);
            return DomainConventions.Run("ChildFields", context, new[] { rule })
                .Where(v => v.Subject == type).ToList();
        }

        // a context for a chosen scope: ConventionContext.For always creates the unit-test scope
        private sealed class ScopedContext : ConventionContext
        {
            public ScopedContext(IReadOnlyList<Type> types, ConventionScope scope)
                : base(Array.Empty<Assembly>(), types, types.Where(IsMetadataType).ToList(),
                    types.Where(t => t.IsEnum).ToList(), new ConventionOptions(), scope) { }
        }

        [Fact]
        public void UnmarkedStatefulField_Reported()
        {
            var violations = Check(typeof(UnmarkedStateful));

            Assert.Equal("_line", Assert.Single(violations).Path);
        }

        [Fact]
        public void MarkedField_UnknownPropertyOrWrongType_Reported()
        {
            Assert.Equal("_line", Assert.Single(Check(typeof(MarkedUnknownProperty))).Path);
            Assert.Equal("_line", Assert.Single(Check(typeof(MarkedWrongPropertyType))).Path);
        }

        [Fact]
        public void TwoFieldsForOneProperty_Reported()
        {
            Assert.NotEmpty(Check(typeof(DuplicateChildField)));
        }

        [Fact]
        public void ListCreatedWithOtherPropertyName_ReportedInUnitTestScopeOnly()
        {
            var unitTest = Check(typeof(WrongListName));
            var startup = Check(typeof(WrongListName), ConventionScope.Startup);

            var violation = Assert.Single(unitTest);
            Assert.Equal("_lines", violation.Path);
            Assert.Contains("creates its list with the property name \"Other\"", violation.Message);
            Assert.Empty(startup);
        }

        [Fact]
        public void NewStatefulChildInUnmarkedInterfaceField_Reported()
        {
            var violations = Check(typeof(InterfaceChildren));

            Assert.Contains(violations, v => v.Path == "_unmarked" && v.Message.Contains("not marked [ChildField]"));
        }

        [Fact]
        public void MarkedFieldDeclaredByInterface_Reported()
        {
            var violations = Check(typeof(InterfaceChildren));

            Assert.Contains(violations, v => v.Path == "_marked" && v.Message.Contains("declared by the child's type"));
        }

        [Fact]
        public void ConstructorWithoutRegistration_Reported_NullAssignmentNot()
        {
            var violations = Check(typeof(NotRegistered)).Where(v => v.Message.Contains("RegisterCurrentChildValues")).ToList();

            Assert.Equal(new[] { "_lines", "_other" }, violations.Select(v => v.Path).OrderBy(p => p).ToArray());
        }

        [Fact]
        public void GoodChildren_NoViolations_InEitherScope()
        {
            Assert.Empty(Check(typeof(GoodChildren)));
            Assert.Empty(Check(typeof(GoodChildren), ConventionScope.Startup));
        }
    }
}
