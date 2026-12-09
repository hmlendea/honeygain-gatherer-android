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
    /// Verifies statically traceable security requirements.
    /// </summary>
    [TestFixture]
    public sealed class SecurityConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingSecrets_ThenNoCredentialLiteralsArePresent()
        {
            string[] suspiciousNames = ["password", "secret", "apikey", "api_key", "connectionstring"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                string[] assignments = root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
                    .Where(variable => suspiciousNames.Any(name => variable.Identifier.ValueText.ToLowerInvariant().Contains(name)))
                    .Where(variable => variable.Initializer is not null && IsLongStringLiteral(variable.Initializer.Value))
                    .Select(variable => variable.Identifier.ValueText)
                    .ToArray();

                Assert.That(assignments, Is.Empty, $"{source}: secrets must be read at run time, never hardcoded.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingTransport_ThenClearTextSchemesAreAbsent()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                string[] clearText = ["\"http://", "\"ftp://", "\"telnet://"];

                Assert.That(
                    clearText.Where(content.Contains).ToArray(),
                    Is.Empty,
                    $"{source}: encrypted transport must be used.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingProcessLaunch_ThenNoUserControlledCommandIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                bool composesShellCommand = content.Contains("/bin/sh", StringComparison.Ordinal) ||
                    content.Contains("/bin/bash", StringComparison.Ordinal) ||
                    content.Contains("UseShellExecute = true", StringComparison.Ordinal);

                Assert.That(
                    composesShellCommand,
                    Is.False,
                    $"{source}: processes must be started directly, not through a shell.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingArchiveBounds_ThenExtractionLimitsAreEnforced()
        {
            string extractor = ArchitectureResources.Read(
                ArchitectureResources.ProductionSourcePrefix,
                "Core/Storage/ImageExtractor.cs");

            Assert.That(extractor, Does.Contain("maximumExtractedBytes"), "The extractor must bound the extracted size.");
            Assert.That(extractor, Does.Contain("maximumArchiveEntries"), "The extractor must bound the entry count.");
            Assert.That(extractor, Does.Contain("MaximumCompressionRatio"), "The extractor must bound the compression ratio.");
            Assert.That(extractor, Does.Contain("IsWithinRoot"), "The extractor must reject entries that escape the runtime root.");
        }

        [Test]
        public void GivenProductionSources_WhenCheckingCredentialsInLogs_ThenThePasswordIsNeverLogged()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] lines = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)
                    .Replace("\r\n", "\n", StringComparison.Ordinal)
                    .Split('\n');

                string[] leaked = lines
                    .Where(line => line.Contains("logger.", StringComparison.Ordinal) || line.Contains("log.", StringComparison.Ordinal))
                    .Where(line => line.Contains("settings.Password", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(leaked, Is.Empty, $"{source}: the account password must never be written to a log.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static bool IsLongStringLiteral(ExpressionSyntax expression)
        {
            if (expression is not LiteralExpressionSyntax literal)
            {
                return false;
            }

            if (!literal.IsKind(SyntaxKind.StringLiteralExpression))
            {
                return false;
            }

            return literal.Token.ValueText.Length >= 8;
        }
    }
}
