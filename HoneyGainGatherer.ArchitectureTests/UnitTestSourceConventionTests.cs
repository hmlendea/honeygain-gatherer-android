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
    /// Verifies unit-test assertion and portability conventions.
    /// </summary>
    [TestFixture]
    public sealed class UnitTestSourceConventionTests
    {
        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenNUnitConstraintAssertionsAreUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();
                string[] forbidden = ["AreEqual", "AreNotEqual", "IsTrue", "IsFalse", "IsNull", "IsNotNull"];

                string[] classicAssertions = root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                    .Select(invocation => invocation.Expression.ToString())
                    .Where(expression => forbidden.Any(name => expression.EndsWith(string.Concat(".", name), StringComparison.Ordinal)))
                    .ToArray();

                Assert.That(classicAssertions, Is.Empty, $"{source}: use NUnit constraint assertions.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenEnvironmentDependentApisAreAbsent()
        {
            string[] forbidden = ["DateTime.Now", "DateTime.Today", "DateTime.UtcNow", "Environment.CurrentDirectory", "Environment.MachineName", "Environment.UserName", "Environment.GetEnvironmentVariable", "CultureInfo.CurrentCulture"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.UnitTestSourcePrefix, source);
                string[] findings = forbidden.Where(content.Contains).ToArray();

                Assert.That(findings, Is.Empty, $"{source}: tests must be environment independent.");
            }
        }

        [Test]
        public void GivenUnitTestSources_WhenChecked_ThenParameterisedTestsHaveAtLeastTwoCases()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.UnitTestSourcePrefix))
            {
                MethodDeclarationSyntax[] underSpecified = Parse(source).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.AttributeLists.SelectMany(list => list.Attributes).Count(attribute => attribute.Name.ToString() == "TestCase") == 1)
                    .ToArray();

                Assert.That(underSpecified.Select(method => method.Identifier.ValueText), Is.Empty, $"{source}: parameterised tests need at least two cases.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.UnitTestSourcePrefix, source), path: source);
    }
}
