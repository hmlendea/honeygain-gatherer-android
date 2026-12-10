using System;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.NUnit;

using NUnit.Framework;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Verifies the compiled dependency direction between the core and the Android host.
    /// </summary>
    [TestFixture]
    public sealed class DependencyBoundaryTests
    {
        [Test]
        public void GivenCoreAssembly_WhenLoaded_ThenOnlyTheCoreAssemblyIsLoaded()
            => Assert.That(
                ProductionArchitecture.CoreModel.Assemblies.Select(assembly => assembly.Name),
                Is.EquivalentTo(new[] { ProductionArchitecture.CoreAssembly.GetName().Name }));

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenItExposesTheDocumentedNamespaces()
        {
            AssertHasCoreTypes();

            Types().That().Are(ProductionArchitecture.CoreTypes)
                .Should().ResideInNamespaceMatching(
                    @"^HoneyGainGatherer\.Core(\.Configuration|\.Logging|\.Processes|\.Registry|\.Runtime|\.Service|\.Storage)?$")
                .Because("every core type must live in one of the documented core namespaces")
                .Check(ProductionArchitecture.CoreModel);
        }

        [Test]
        public void GivenCoreAssembly_WhenInspected_ThenItDoesNotDependOnTheAndroidHost()
        {
            AssertHasCoreTypes();

            Types().That().Are(ProductionArchitecture.CoreTypes)
                .Should().NotDependOnAny(Types().That().ResideInNamespaceMatching(@"^HoneyGainGatherer(\.Platform)?$"))
                .Because("the core must remain platform-independent")
                .Check(ProductionArchitecture.CoreModel);
        }

        [TestCase("Android")]
        [TestCase("AndroidX")]
        [TestCase("Java")]
        [TestCase("Microsoft.AspNetCore")]
        [TestCase("Microsoft.EntityFrameworkCore")]
        [TestCase("Amazon.DynamoDBv2")]
        [TestCase("Dapper")]
        [TestCase("MediatR")]
        public void GivenCoreAssembly_WhenCheckingReferences_ThenPlatformAndPersistenceAssembliesAreAbsent(string forbiddenPrefix)
        {
            AssemblyName[] references = ProductionArchitecture.CoreAssembly.GetReferencedAssemblies();

            Assert.That(references, Is.Not.Empty, "The core assembly references must be inspected.");

            Assert.That(
                references.Select(GetReferenceName)
                    .Where(name => name.StartsWith(forbiddenPrefix, StringComparison.OrdinalIgnoreCase)),
                Is.Empty,
                $"The core assembly must not reference {forbiddenPrefix}.");
        }

        [Test]
        public void GivenCoreAssembly_WhenCheckingReferences_ThenTestAssembliesAreAbsent()
        {
            AssemblyName[] references = ProductionArchitecture.CoreAssembly.GetReferencedAssemblies();

            Assert.That(references, Is.Not.Empty, "The core assembly references must be inspected.");

            Assert.That(
                references.Select(GetReferenceName).Where(IsTestDependency),
                Is.Empty,
                "The core assembly must remain independent of test assemblies and frameworks.");
        }

        [TestCase("HoneyGainGatherer.Core", "HoneyGainGatherer.Core/HoneyGainGatherer.Core.csproj")]
        [TestCase("HoneyGainGatherer", "HoneyGainGatherer/HoneyGainGatherer.csproj")]
        public void GivenProductionProjects_WhenInspected_ThenInternalsAreNotExposed(string assemblyName, string projectPath)
        {
            string project = ArchitectureResources.Read(ArchitectureResources.ProjectFilePrefix, projectPath);

            Assert.That(
                project.Contains("InternalsVisibleTo", StringComparison.Ordinal),
                Is.False,
                $"{assemblyName}: production projects must not declare InternalsVisibleTo.");

            if (string.Equals(assemblyName, "HoneyGainGatherer.Core", StringComparison.Ordinal))
            {
                Assert.That(
                    ProductionArchitecture.CoreAssembly.GetCustomAttributesData()
                        .Where(attribute => Type.Equals(attribute.AttributeType, typeof(InternalsVisibleToAttribute))),
                    Is.Empty,
                    "The core assembly must not expose internals to friend assemblies.");
            }
        }

        [Test]
        public void GivenProductionProjects_WhenInspected_ThenTheCoreDoesNotReferenceTheAndroidHost()
        {
            string project = ArchitectureResources.Read(
                ArchitectureResources.ProjectFilePrefix,
                "HoneyGainGatherer.Core/HoneyGainGatherer.Core.csproj");

            Assert.That(
                project.Contains("HoneyGainGatherer/HoneyGainGatherer.csproj", StringComparison.Ordinal),
                Is.False,
                "The core project must not reference the Android host project.");
        }

        [Test]
        public void GivenAndroidHostProject_WhenInspected_ThenItReferencesTheCore()
        {
            string project = ArchitectureResources.Read(
                ArchitectureResources.ProjectFilePrefix,
                "HoneyGainGatherer/HoneyGainGatherer.csproj");

            Assert.That(
                project.Contains("HoneyGainGatherer.Core.csproj", StringComparison.Ordinal),
                Is.True,
                "The Android host must depend on the core.");
        }

        [Test]
        public void GivenCoreServiceClasses_WhenInspected_ThenEveryEligibleClassHasAColocatedInterface()
        {
            AssertHasCoreTypes();

            string[] missingInterfaces = ProductionArchitecture.CoreAssembly.GetTypes()
                .Where(type => type.IsClass && type.IsPublic && !type.IsAbstract && !type.IsSealed)
                .Where(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly).Length > 0)
                .Where(type => ProductionArchitecture.CoreAssembly.GetType(GetInterfaceName(type)) is null)
                .Select(GetTypeName)
                .ToArray();

            Assert.That(
                missingInterfaces,
                Is.Empty,
                "Every non-static public core class with public instance methods must have a colocated I-prefixed interface.");
        }

        [Test]
        public void GivenCoreInterfaces_WhenInspected_ThenTheirImplementationsExist()
        {
            AssertHasCoreTypes();

            Type[] interfaces = ProductionArchitecture.CoreAssembly.GetTypes()
                .Where(type => type.IsInterface && type.IsPublic)
                .Where(type => type.Name.StartsWith('I') && type.Name.Length > 1 && char.IsUpper(type.Name[1]))
                .ToArray();

            Assert.That(interfaces, Is.Not.Empty, "The core assembly must declare interfaces.");

            Type[] coreImplementations = ProductionArchitecture.CoreAssembly.GetTypes()
                .Where(type => type.IsClass && !type.IsAbstract)
                .ToArray();

            string[] hostSources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.StartsWith("Android/", StringComparison.Ordinal))
                .Select(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path))
                .ToArray();

            string[] unimplementedInterfaces = interfaces
                .Where(declaredInterface => coreImplementations.All(type => !declaredInterface.IsAssignableFrom(type)))
                .Where(declaredInterface => hostSources.Any(source => source.Contains(declaredInterface.Name, StringComparison.Ordinal)) is false)
                .Select(type => type.Name)
                .ToArray();

            Assert.That(
                unimplementedInterfaces,
                Is.Empty,
                "Every core interface must be implemented in the core or by the Android host.");
        }

        private static void AssertHasCoreTypes()
            => ProductionArchitecture.AssertTypesExist(ProductionArchitecture.CoreTypes, "core production");

        private static string GetTypeName(Type type)
        {
            if (type.FullName is null)
            {
                return type.Name;
            }

            return type.FullName;
        }

        private static string GetInterfaceName(Type type)
        {
            string typeName = GetTypeName(type);
            int separatorIndex = typeName.LastIndexOf('.');

            if (separatorIndex < 0)
            {
                return string.Concat("I", type.Name);
            }

            return string.Concat(typeName[..(separatorIndex + 1)], "I", type.Name);
        }

        private static string GetReferenceName(AssemblyName reference)
        {
            if (reference.Name is null)
            {
                return string.Empty;
            }

            return reference.Name;
        }

        private static bool IsTestDependency(string reference)
            => reference.Contains("Tests", StringComparison.OrdinalIgnoreCase) ||
                reference.Contains("NUnit", StringComparison.OrdinalIgnoreCase) ||
                reference.Contains("Moq", StringComparison.OrdinalIgnoreCase) ||
                reference.Contains("ArchUnit", StringComparison.OrdinalIgnoreCase) ||
                reference.Contains("Test.Sdk", StringComparison.OrdinalIgnoreCase) ||
                reference.Contains("testhost", StringComparison.OrdinalIgnoreCase) ||
                reference.Contains("coverlet", StringComparison.OrdinalIgnoreCase);
    }
}
