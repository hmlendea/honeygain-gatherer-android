using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Records the C# instruction areas that are genuinely inapplicable to this repository,
    /// together with the evidence for that classification.
    /// </summary>
    [TestFixture]
    public sealed class ApplicabilityConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingControllers_ThenNoAspNetControllerIsPresent()
        {
            string[] controllerSources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.EndsWith("Controller.cs", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                controllerSources,
                Is.Empty,
                "The controller conventions are marked inapplicable: this repository hosts no HTTP API.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingMonoGame_ThenNoNuciXnaGuiIsPresent()
        {
            string[] gameOnlySources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                    .Contains("NuciXNA", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                gameOnlySources,
                Is.Empty,
                "The MonoGame/NuciXNA conventions are marked inapplicable: this repository is not a game project.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingIntegrationTests_ThenTheProjectDeclaresNone()
        {
            string[] integrationProjects = ArchitectureResources.GetPaths(ArchitectureResources.ProjectFilePrefix)
                .Where(path => path.EndsWith("IntegrationTests.csproj", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                integrationProjects,
                Is.Empty,
                "The integration-testing conventions are marked inapplicable: the device host is verified manually.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingCustomExceptions_ThenOnlyBclExceptionsAreDeclared()
        {
            string[] customExceptions = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.EndsWith("Exception.cs", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                customExceptions,
                Is.Empty,
                "The custom-exception conventions are marked inapplicable: every thrown type is a BCL exception.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingDataObjects_ThenNoAspNetDtoContractIsPresent()
        {
            string[] dataObjects = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.Contains("/Api/", StringComparison.Ordinal) ||
                    path.Contains("/Requests/", StringComparison.Ordinal) ||
                    path.Contains("/Responses/", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                dataObjects,
                Is.Empty,
                "The API data-object and request/response DTO conventions are marked inapplicable: no HTTP API contract exists.");
        }

        [Test]
        public void GivenProductionProjects_WhenCheckingPackages_ThenNoEnumerationPackageIsUsed()
        {
            string[] enumerationPackages = ArchitectureResources.GetPaths(ArchitectureResources.ProjectFilePrefix)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProjectFilePrefix, path)
                    .Contains("Enums.NET", StringComparison.Ordinal) ||
                    ArchitectureResources.Read(ArchitectureResources.ProjectFilePrefix, path)
                        .Contains("Ardalis.SmartEnum", StringComparison.Ordinal))
                .ToArray();

            Assert.That(
                enumerationPackages,
                Is.Empty,
                "No enumeration package is in use, so no enumeration-package rule applies.");
        }
    }
}
