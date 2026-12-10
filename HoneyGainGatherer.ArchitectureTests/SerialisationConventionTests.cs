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
    /// Verifies JSON serialisation and date-formatting conventions.
    /// </summary>
    [TestFixture]
    public sealed class SerialisationConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingJsonOptions_ThenOptionsAreCached()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                ObjectCreationExpressionSyntax[] allocations = Parse(source).GetRoot().DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => string.Equals(creation.Type.ToString(), "JsonSerializerOptions", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(allocations, Is.Empty, $"{source}: JsonSerializerOptions must be cached in static readonly fields.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingDateFormatting_ThenFormatProvidersAreSpecified()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] invalidCalls = Parse(source).GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>()
                    .Where(invocation => IsDateFormattingReceiver(invocation.Expression))
                    .Where(invocation => invocation.ArgumentList.Arguments.Count == 0)
                    .Select(invocation => invocation.ToString())
                    .ToArray();

                Assert.That(invalidCalls, Is.Empty, $"{source}: date formatting must specify a format or provider.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static bool IsDateFormattingReceiver(ExpressionSyntax expression)
        {
            string text = expression.ToString();

            if (!text.EndsWith(".ToString", StringComparison.Ordinal))
            {
                return false;
            }

            return text.Contains("DateTime", StringComparison.Ordinal) ||
                text.Contains("DateOnly", StringComparison.Ordinal) ||
                text.Contains("TimeOnly", StringComparison.Ordinal);
        }
    }
}
