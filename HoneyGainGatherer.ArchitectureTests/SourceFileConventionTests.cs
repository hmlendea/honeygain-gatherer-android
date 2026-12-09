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
    /// Verifies source-file, namespace, and declaration-shape conventions.
    /// </summary>
    [TestFixture]
    public sealed class SourceFileConventionTests
    {
        private static IEnumerable<string> ProductionSources
            => ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix);

        [Test]
        public void GivenProductionSources_WhenChecked_ThenEveryFileDeclaresExactlyOneTypeMatchingItsName()
        {
            IReadOnlyList<string> sources = ProductionSources.ToArray();

            Assert.That(sources, Is.Not.Empty, "No production sources were embedded.");

            foreach (string source in sources)
            {
                SyntaxNode root = Parse(source).GetRoot();
                string[] declarations = root.DescendantNodes()
                    .OfType<BaseTypeDeclarationSyntax>()
                    .Where(declaration => declaration.Parent is CompilationUnitSyntax || declaration.Parent is BaseNamespaceDeclarationSyntax)
                    .Select(declaration => declaration.Identifier.ValueText)
                    .Concat(root.DescendantNodes().OfType<DelegateDeclarationSyntax>().Where(declaration => declaration.Parent is CompilationUnitSyntax || declaration.Parent is BaseNamespaceDeclarationSyntax).Select(declaration => declaration.Identifier.ValueText))
                    .ToArray();

                Assert.That(declarations, Has.Length.EqualTo(1), $"{source}: exactly one type declaration is required.");
                Assert.That(declarations[0], Is.EqualTo(ArchitectureResources.GetFileStem(source)), $"{source}: type and file names must match.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNamespacesMirrorFolders()
        {
            foreach (string source in ProductionSources)
            {
                BaseNamespaceDeclarationSyntax[] namespaces = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<BaseNamespaceDeclarationSyntax>()
                    .ToArray();

                Assert.That(namespaces, Has.Length.EqualTo(1), $"{source}: exactly one namespace is required.");

                string expectedNamespace = GetExpectedNamespace(source);

                Assert.That(namespaces[0].Name.ToString(), Is.EqualTo(expectedNamespace), $"{source}: namespace must mirror its folder.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenBlockNamespacesAndExplicitAccessibilityAreUsed()
        {
            foreach (string source in ProductionSources)
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(content, Does.Not.Match(@"(?m)^\s*namespace\s+[A-Za-z_][A-Za-z0-9_.]*\s*;"), $"{source}: file-scoped namespaces are forbidden.");
                Assert.That(content, Does.Not.Match(@"(?m)^\s*#(end)?region\b"), $"{source}: regions are forbidden.");
                Assert.That(content, Does.Not.Match(@"(?m)^\s*#nullable\s+"), $"{source}: nullable directives are forbidden.");

                IEnumerable<BaseTypeDeclarationSyntax> types = Parse(source).GetRoot().DescendantNodes().OfType<BaseTypeDeclarationSyntax>();

                Assert.That(types, Is.Not.Empty, $"{source}: source must declare a type.");

                foreach (BaseTypeDeclarationSyntax type in types)
                {
                    Assert.That(HasAccessibility(type.Modifiers), Is.True, $"{source}: type '{type.Identifier.ValueText}' needs explicit accessibility.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNoTrailingWhitespaceOrBlankLinesPrecedeClosingDelimiters()
        {
            foreach (string source in ProductionSources)
            {
                string content = ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source);

                Assert.That(content, Does.Not.Match(@"[ \t]+(\r?\n)"), $"{source}: trailing whitespace is forbidden.");
                Assert.That(content, Does.Not.Match(@"\n[ \t]*\n[ \t]*[}\])]"), $"{source}: blank lines before closing delimiters are forbidden.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static string GetExpectedNamespace(string source)
        {
            string[] segments = source.Split('/');

            if (segments.Length < 2)
            {
                return "HoneyGainGatherer";
            }

            // The embedded layout prefixes each source with its project folder, which the
            // project's root namespace already covers, so it is dropped before the mapping.
            string projectSegment = segments[0];
            string rootNamespace = string.Equals(projectSegment, "Core", StringComparison.Ordinal)
                ? "HoneyGainGatherer.Core"
                : "HoneyGainGatherer";

            string[] directories = segments[1..^1];

            if (directories.Length == 0)
            {
                return rootNamespace;
            }

            return string.Concat(rootNamespace, ".", string.Join('.', directories));
        }

        private static bool HasAccessibility(SyntaxTokenList modifiers)
            => modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword) ||
                modifier.IsKind(SyntaxKind.PrivateKeyword) ||
                modifier.IsKind(SyntaxKind.ProtectedKeyword) ||
                modifier.IsKind(SyntaxKind.InternalKeyword));
    }
}
