using System;
using System.Collections.Generic;
using System.Linq;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Verifies unit-test source structure and framework conventions.
    /// </summary>
    [TestFixture]
    public sealed class TestSourceConventionTests
    {
        private static IEnumerable<string> IntegrationTestSources
            => ArchitectureResources.GetPaths("IntegrationTestSources/");

        [Test]
        public void GivenIntegrationTestSources_WhenChecked_ThenTheyUseNUnitAndDoNotUseXunit()
        {
            IEnumerable<string> sources = IntegrationTestSources.ToArray();

            Assert.That(sources, Is.Not.Empty, "No integration-test sources were embedded.");

            foreach (string source in sources)
            {
                SyntaxNode root = CSharpSyntaxTree.ParseText(ArchitectureResources.Read("IntegrationTestSources/", source)).GetRoot();
                string[] xunitImports = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
                    .Select(GetDirectiveName)
                    .Where(name => name.StartsWith("Xunit", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(xunitImports, Is.Empty, $"{source}: xunit is forbidden in integration tests.");
            }
        }

        [Test]
        public void GivenIntegrationTestSources_WhenChecked_ThenMethodsUseTheGivenWhenThenName()
        {
            foreach (string source in IntegrationTestSources)
            {
                MethodDeclarationSyntax[] invalidNames = CSharpSyntaxTree.ParseText(ArchitectureResources.Read("IntegrationTestSources/", source))
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => attribute.Name.ToString() is "Test" or "TestCase"))
                    .Where(method => !method.Identifier.ValueText.StartsWith("Given", StringComparison.Ordinal) ||
                        !method.Identifier.ValueText.Contains("_When", StringComparison.Ordinal) ||
                        !method.Identifier.ValueText.Contains("_Then", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(invalidNames, Is.Empty, $"{source}: integration tests need Given_When_Then names.");
            }
        }

        [Test]
        public void GivenIntegrationTestSources_WhenChecked_ThenTheyDoNotUseReflectionOrLocalServices()
        {
            string[] forbidden = ["System.Reflection", "localhost", "127.0.0.1", "Environment.MachineName", "Environment.UserName", "Environment.GetEnvironmentVariable"];

            foreach (string source in IntegrationTestSources)
            {
                string content = ArchitectureResources.Read("IntegrationTestSources/", source);

                Assert.That(forbidden.Where(content.Contains).ToArray(), Is.Empty, $"{source}: integration tests must be deterministic and machine independent.");
            }
        }

        [Test]
        public void GivenIntegrationTestSources_WhenChecked_ThenFixturesUseTheNUnitFixtureAttribute()
        {
            foreach (string source in IntegrationTestSources)
            {
                ClassDeclarationSyntax[] fixtures = CSharpSyntaxTree.ParseText(ArchitectureResources.Read("IntegrationTestSources/", source))
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.Identifier.ValueText.EndsWith("Tests", StringComparison.Ordinal))
                    .ToArray();

                foreach (ClassDeclarationSyntax fixture in fixtures)
                {
                    Assert.That(
                        fixture.AttributeLists.SelectMany(list => list.Attributes).Any(attribute => attribute.Name.ToString() == "TestFixture"),
                        Is.True,
                        $"{source}: fixture '{fixture.Identifier.ValueText}' needs [TestFixture].");
                }
            }
        }

        [Test]
        public void GivenIntegrationTestSources_WhenChecked_ThenEveryFileContainsARealTemporaryResource()
        {
            string[] fixtures = IntegrationTestSources
                .Where(source => source.Contains("Storage/", StringComparison.Ordinal) ||
                    source.Contains("EndToEnd", StringComparison.Ordinal) ||
                    source.Contains("Configuration/JsonSettingsStore", StringComparison.Ordinal))
                .ToArray();

            Assert.That(fixtures, Is.Not.Empty, "No integration-test fixtures were embedded.");

            foreach (string source in fixtures)
            {
                string content = ArchitectureResources.Read("IntegrationTestSources/", source);

                Assert.That(content.Contains("TemporaryDirectory", StringComparison.Ordinal), Is.True, $"{source}: integration tests must isolate resources.");
            }
        }

        [Test]
        public void GivenIntegrationTestSources_WhenChecked_ThenExternalNetworkDependenciesAreStubbed()
        {
            foreach (string source in IntegrationTestSources)
            {
                string content = ArchitectureResources.Read("IntegrationTestSources/", source);

                if (content.Contains("HttpClient", StringComparison.Ordinal))
                {
                    Assert.That(content.Contains("Handler", StringComparison.Ordinal), Is.True, $"{source}: HTTP integration tests must use a deterministic handler.");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenFixturesUseNUnitAndGivenWhenThenNames()
        {
            IEnumerable<string> sources = ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix);

            Assert.That(sources, Is.Not.Empty, "No unit-test sources were embedded.");

            foreach (string source in sources)
            {
                SyntaxNode root = Parse(ArchitectureResources.UnitTestSourcePrefix, source).GetRoot();
                string[] xunitNames = root.DescendantNodes().OfType<UsingDirectiveSyntax>()
                    .Select(GetDirectiveName)
                    .Where(name => name.StartsWith("Xunit", StringComparison.Ordinal))
                    .ToArray();

                string[] invalidTestNames = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => HasAttribute(method.AttributeLists, "Test") || HasAttribute(method.AttributeLists, "TestCase"))
                    .Select(method => method.Identifier.ValueText)
                    .Where(name => !name.StartsWith("Given", StringComparison.Ordinal) || !name.Contains("_When", StringComparison.Ordinal) || !name.Contains("_Then", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(xunitNames, Is.Empty, $"{source}: NUnit is required; xunit is forbidden.");
                Assert.That(invalidTestNames, Is.Empty, $"{source}: tests must use Given_When_Then names.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenFixturesHaveTheNUnitFixtureAttribute()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix))
            {
                ClassDeclarationSyntax[] fixtures = Parse(ArchitectureResources.UnitTestSourcePrefix, source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.Identifier.ValueText.EndsWith("Tests", StringComparison.Ordinal))
                    .ToArray();

                foreach (ClassDeclarationSyntax fixture in fixtures)
                {
                    Assert.That(HasAttribute(fixture.AttributeLists, "TestFixture"), Is.True, $"{source}: fixture '{fixture.Identifier.ValueText}' needs [TestFixture].");
                }
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenReflectionAndIntegrationFixturesAreAbsent()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix))
            {
                SyntaxNode root = Parse(ArchitectureResources.UnitTestSourcePrefix, source).GetRoot();
                Assert.That(root.DescendantNodes().OfType<UsingDirectiveSyntax>().Select(GetDirectiveName).Where(name => name == "System.Reflection"), Is.Empty, $"{source}: reflection is forbidden in unit tests.");
                Assert.That(root.DescendantNodes().OfType<ClassDeclarationSyntax>().Select(type => type.Identifier.ValueText).Where(name => name.EndsWith("IntegrationTests", StringComparison.Ordinal)), Is.Empty, $"{source}: integration tests need a dedicated project.");
            }
        }

        private static SyntaxTree Parse(string prefix, string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(prefix, source), path: source);

        private static bool HasAttribute(SyntaxList<AttributeListSyntax> lists, string name)
            => lists.SelectMany(list => list.Attributes).Any(attribute => string.Equals(attribute.Name.ToString(), name, StringComparison.Ordinal));

        private static string GetDirectiveName(UsingDirectiveSyntax directive)
        {
            if (directive.Name is null)
            {
                return string.Empty;
            }

            return directive.Name.ToString();
        }
    }
}
