using System;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using A5Soft.CARMA.Domain.Metadata.DataAnnotations;

namespace A5Soft.CARMA.Domain.Tests.Infrastructure
{
    /// <summary>
    /// Assemblies other than the test assembly, for the resource cases: an empty dynamic assembly declaring the given
    /// resource types (none at all, if none are given). Each call creates a new assembly.
    /// </summary>
    public static class TestAssemblies
    {
        public static Assembly WithResources(params Type[] resourceTypes)
        {
            var constructor = typeof(DisplayResourcesAttribute).GetConstructor(new[] { typeof(Type) });
            var order = typeof(DisplayResourcesAttribute).GetProperty(nameof(DisplayResourcesAttribute.Order));
            var attributes = (resourceTypes ?? Array.Empty<Type>())
                .Select((t, i) => new CustomAttributeBuilder(constructor, new object[] { t },
                    new[] { order }, new object[] { i }))
                .ToArray();

            return AssemblyBuilder.DefineDynamicAssembly(
                new AssemblyName("CarmaTest.Dynamic" + Guid.NewGuid().ToString("N")),
                AssemblyBuilderAccess.Run, attributes);
        }
    }
}
