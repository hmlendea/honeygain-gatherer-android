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
    /// Verifies naming conventions for production declarations.
    /// </summary>
    [TestFixture]
    public sealed class NamingConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenDeclarationsUseTheRequiredNamingForms()
        {
            IEnumerable<string> sources = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix);

            foreach (string source in sources)
            {
                SyntaxNode root = CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)).GetRoot();

                Assert.That(root.DescendantNodes().OfType<InterfaceDeclarationSyntax>().Select(type => type.Identifier.ValueText).Where(name => !IsPascal(name) || !name.StartsWith('I')), Is.Empty, $"{source}: interfaces need I-prefixed PascalCase names.");
                Assert.That(root.DescendantNodes().OfType<ClassDeclarationSyntax>().Select(type => type.Identifier.ValueText).Where(name => !IsPascal(name)), Is.Empty, $"{source}: classes need PascalCase names.");
                Assert.That(root.DescendantNodes().OfType<MethodDeclarationSyntax>().Select(method => method.Identifier.ValueText).Where(name => !IsPascal(name)), Is.Empty, $"{source}: methods need PascalCase names.");
                Assert.That(root.DescendantNodes().OfType<FieldDeclarationSyntax>().SelectMany(field => field.Declaration.Variables).Select(variable => variable.Identifier.ValueText).Where(name => name.StartsWith('_')), Is.Empty, $"{source}: fields must not use underscore prefixes.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenBooleanPropertiesUseSemanticPrefixes()
        {
            string[] prefixes = ["Is", "Has", "Does", "Are", "Was", "Were", "Can", "Should"];

            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)).GetRoot();

                string[] invalid = root.DescendantNodes().OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.Type is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.BoolKeyword))
                    .Select(property => property.Identifier.ValueText)
                    .Where(name => prefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal)) is false)
                    .ToArray();

                Assert.That(invalid, Is.Empty, $"{source}: boolean properties need semantic prefixes.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenInterfaceNamespacesAreNotUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)).GetRoot();

                Assert.That(root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().Select(namespaceDeclaration => namespaceDeclaration.Name.ToString()).Where(name => name.EndsWith(".Interfaces", StringComparison.Ordinal)), Is.Empty, $"{source}: interfaces must be colocated.");
            }
        }

        private static bool IsPascal(string name)
            => name.Length > 0 && char.IsUpper(name[0]);
    }
}
