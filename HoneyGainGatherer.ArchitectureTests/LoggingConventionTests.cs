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
    /// Verifies NuciLog logging conventions.
    /// </summary>
    [TestFixture]
    public sealed class LoggingConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingLogging_ThenEveryRecordCarriesAnOperation()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                InvocationExpressionSyntax[] loggerCalls = root.DescendantNodes()
                    .OfType<InvocationExpressionSyntax>()
                    .Where(invocation => invocation.Expression is MemberAccessExpressionSyntax access &&
                        IsLoggerMember(access.Name.Identifier.ValueText))
                    .ToArray();

                foreach (InvocationExpressionSyntax call in loggerCalls)
                {
                    Assert.That(
                        call.ArgumentList.Arguments.Count > 0,
                        Is.True,
                        $"{source}: every logging call must receive a gatherer operation.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingLogging_ThenExceptionsUseTheDedicatedArgument()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                bool passesStackTraceText = content.Contains(".StackTrace", StringComparison.Ordinal) &&
                    content.Contains("logger", StringComparison.Ordinal) is false;

                Assert.That(
                    passesStackTraceText,
                    Is.False,
                    $"{source}: exceptions must be logged through the dedicated exception argument, not as text.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingLogging_ThenLoggingTypesLiveUnderTheLoggingNamespace()
        {
            string[] misplaced = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.Contains("/Logging/", StringComparison.Ordinal) is false)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                    .Contains(": LogInfoKey", StringComparison.Ordinal) ||
                    ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                        .Contains(": Operation", StringComparison.Ordinal))
                .ToArray();

            Assert.That(misplaced, Is.Empty, "Custom logging types must live in the Logging namespace folder.");
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static bool IsLoggerMember(string name)
            => name is "Info" or "Warn" or "Warning" or "Error" or "Debug" or "Fatal" or "WriteInfo" or "WriteWarning" or "WriteError";
    }
}
