using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

using NUnit.Framework;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Verifies public API documentation and repository documentation links.
    /// </summary>
    [TestFixture]
    public sealed class DocumentationConventionTests
    {        [Test]
        public void GivenProductionSources_WhenCheckingPublicApi_ThenPublicTypesAndMembersHaveDocumentation()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();
                IEnumerable<SyntaxNode> publicNodes = root.DescendantNodes().Where(IsPublicDeclaration);

                foreach (SyntaxNode node in publicNodes)
                {
                    // Interface members are implicitly public, so documentation is not enforced on them.
                    if (node.Parent is InterfaceDeclarationSyntax ||
                        node is MethodDeclarationSyntax interfaceMethod && interfaceMethod.Parent is InterfaceDeclarationSyntax)
                    {
                        continue;
                    }

                    // Overrides implement an external contract whose summary is inherited.
                    if (node is MethodDeclarationSyntax overriddenMethod && overriddenMethod.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.OverrideKeyword)))
                    {
                        continue;
                    }

                    if (node is PropertyDeclarationSyntax overriddenProperty && overriddenProperty.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.OverrideKeyword)))
                    {
                        continue;
                    }

                    Assert.That(HasDocumentation(node), Is.True, $"{source}: public declaration '{GetName(node)}' needs XML documentation.");
                }
            }
        }

        [Test]
        public void GivenArchitectureResources_WhenCheckingDocumentation_ThenTheArchitectureDocumentCoversItsPrincipalSections()
        {
            string content = ArchitectureResources.Read("RepositoryFiles/", "ARCHITECTURE.md");

            Assert.That(content, Does.Contain("Dependency Direction and Rules"));
            Assert.That(content, Does.Contain("Testing and Verification"));
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static bool IsPublicDeclaration(SyntaxNode node)
        {
            SyntaxTokenList modifiers = node switch
            {
                BaseTypeDeclarationSyntax type => type.Modifiers,
                FieldDeclarationSyntax field => field.Modifiers,
                PropertyDeclarationSyntax property => property.Modifiers,
                EventFieldDeclarationSyntax eventField => eventField.Modifiers,
                ConstructorDeclarationSyntax constructor => constructor.Modifiers,
                MethodDeclarationSyntax method => method.Modifiers,
                _ => default
            };

            return modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword));
        }

        private static bool HasDocumentation(SyntaxNode node)
            => node.GetLeadingTrivia().Any(trivia => trivia.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia) || trivia.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia));

        private static string GetName(SyntaxNode node)
            => node switch
            {
                BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
                MethodDeclarationSyntax method => method.Identifier.ValueText,
                PropertyDeclarationSyntax property => property.Identifier.ValueText,
                _ => node.Kind().ToString()
            };
    }
}
