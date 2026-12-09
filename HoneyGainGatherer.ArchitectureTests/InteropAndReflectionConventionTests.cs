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
    /// Verifies interop, reflection, and unsafe-code prohibitions.
    /// </summary>
    [TestFixture]
    public sealed class InteropAndReflectionConventionTests
    {
        private static readonly string[] ForbiddenAttributes =
        [
            "DllImport",
            "LibraryImport",
            "UnmanagedCallersOnly"
        ];

        [Test]
        public void GivenProductionSources_WhenCheckingInterop_ThenNoNativeInteropIsDeclared()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                string[] interopAttributes = root.DescendantNodes()
                    .OfType<AttributeSyntax>()
                    .Select(attribute => attribute.Name.ToString())
                    .Where(name => ForbiddenAttributes.Contains(name, StringComparer.Ordinal))
                    .ToArray();

                Assert.That(interopAttributes, Is.Empty, $"{source}: managed code only; native interop is forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingReflection_ThenNoReflectionApiIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                bool usesReflection = root.DescendantNodes()
                    .OfType<UsingDirectiveSyntax>()
                    .Any(directive => IsReflectionDirective(directive));

                Assert.That(usesReflection, Is.False, $"{source}: reflection is forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingUnsafeCode_ThenNoUnsafeBlocksOrPointersAreDeclared()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                Assert.That(
                    root.DescendantNodes().OfType<UnsafeStatementSyntax>(),
                    Is.Empty,
                    $"{source}: unsafe blocks are forbidden.");

                Assert.That(
                    root.DescendantNodes().OfType<PointerTypeSyntax>(),
                    Is.Empty,
                    $"{source}: pointer types are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingAssemblyLoading_ThenNoDynamicAssemblyLoadIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);
                string[] forbidden = ["Assembly.LoadFrom", "Assembly.LoadFile", "Activator.CreateInstance", "Type.GetType"];

                Assert.That(
                    forbidden.Where(content.Contains).ToArray(),
                    Is.Empty,
                    $"{source}: types and assemblies must not be loaded by name.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static bool IsReflectionDirective(UsingDirectiveSyntax directive)
            => directive.Name is not null &&
                string.Equals(directive.Name.ToString(), "System.Reflection", StringComparison.Ordinal);
    }
}