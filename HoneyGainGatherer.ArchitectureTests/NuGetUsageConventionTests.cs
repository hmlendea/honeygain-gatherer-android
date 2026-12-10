using System;
using System.Collections.Generic;
using System.Linq;

using NUnit.Framework;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Verifies the NuciWeb-based networking conventions of hmlendea repositories.
    /// </summary>
    [TestFixture]
    public sealed class NuGetUsageConventionTests
    {
        [Test]
        public void GivenProductionProject_WhenCheckingNetworking_ThenNuciWebHttpIsReferenced()
        {
            string project = ArchitectureResources.Read(
                ArchitectureResources.ProjectFilePrefix,
                "HoneyGainGatherer/HoneyGainGatherer.csproj");

            Assert.That(
                project.Contains("NuciWeb.HTTP", StringComparison.Ordinal),
                Is.True,
                "hmlendea repositories must depend on NuciWeb.HTTP for networking.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingHttpClients_ThenTheyAreCreatedThroughNuciWebHttp()
        {
            string host = ArchitectureResources.Read(
                ArchitectureResources.ProductionSourcePrefix,
                "Android/Platform/AndroidGathererRuntime.cs");

            Assert.That(
                host.Contains("HttpClientCreator.Create", StringComparison.Ordinal),
                Is.True,
                "HttpClient instances must be created through the NuciWeb.HTTP creator.");

            string[] rawClients = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                    .Contains("new HttpClient(", StringComparison.Ordinal))
                .Where(path => path.EndsWith("AndroidGathererRuntime.cs", StringComparison.Ordinal) is false)
                .ToArray();

            Assert.That(
                rawClients,
                Is.Empty,
                "HttpClient must not be constructed directly outside the composition root.");
        }

        [Test]
        public void GivenProductionProject_WhenCheckingPackages_ThenNoRawHttpLibraryIsReferenced()
        {
            string project = ArchitectureResources.Read(
                ArchitectureResources.ProjectFilePrefix,
                "HoneyGainGatherer/HoneyGainGatherer.csproj");

            string[] forbidden = ["System.Net.Http.Json", "RestSharp", "Flurl"];

            Assert.That(
                forbidden.Where(project.Contains).ToArray(),
                Is.Empty,
                "Raw HTTP libraries must not bypass NuciWeb.HTTP.");
        }
    }
}
