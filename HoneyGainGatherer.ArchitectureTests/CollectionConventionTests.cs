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
    /// Verifies public collection contracts and collection-expression usage.
    /// </summary>
    [TestFixture]
    public sealed class CollectionConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingPublicCollectionContracts_ThenIEnumerableIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();
                string[] forbidden = ["IReadOnlyList", "IReadOnlyCollection", "IReadOnlyDictionary", "IList", "ICollection", "HashSet"];

                string[] violations = root.DescendantNodes().OfType<MemberDeclarationSyntax>()
                    .SelectMany(GetPublicTypes)
                    .Where(type => forbidden.Any(type.Contains))
                    .ToArray();

                Assert.That(violations, Is.Empty, $"{source}: public collection contracts must use IEnumerable<T>.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingCollectionCreation_ThenCollectionExpressionsAreUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                ObjectCreationExpressionSyntax[] collectionCreations = Parse(source).GetRoot().DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
                    .Where(creation => creation.Type.ToString().StartsWith("List<", StringComparison.Ordinal) || creation.Type.ToString().StartsWith("Dictionary<", StringComparison.Ordinal))
                    .ToArray();

                Assert.That(collectionCreations, Is.Empty, $"{source}: use collection expressions for collection construction.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static IEnumerable<string> GetPublicTypes(MemberDeclarationSyntax member)
        {
            if (member is PropertyDeclarationSyntax property && HasPublic(property.Modifiers))
            {
                yield return property.Type.ToString();
            }

            if (member is MethodDeclarationSyntax method && HasPublic(method.Modifiers))
            {
                yield return method.ReturnType.ToString();
                foreach (ParameterSyntax parameter in method.ParameterList.Parameters)
                {
                    if (parameter.Type is not null)
                    {
                        yield return parameter.Type.ToString();
                    }
                }
            }
        }

        private static bool HasPublic(SyntaxTokenList modifiers)
            => modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword) || modifier.IsKind(SyntaxKind.ProtectedKeyword));
    }
}
