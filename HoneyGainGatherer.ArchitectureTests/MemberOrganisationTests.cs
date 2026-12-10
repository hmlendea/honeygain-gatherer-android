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
    /// Verifies member grouping, ordering, and overload conventions.
    /// </summary>
    [TestFixture]
    public sealed class MemberOrganisationTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenFieldModifierOrderIsRespected()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                int[] orders = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Select(GetFieldOrder)
                    .Where(order => order >= 0)
                    .ToArray();

                Assert.That(orders, Is.Ordered, $"{source}: constants, static readonly, static, readonly, and mutable fields must appear in that order.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenOverloadsAreAdjacentAndOrderedByParameterCount()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                foreach (IGrouping<string, MethodDeclarationSyntax> group in Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .GroupBy(method => method.Identifier.ValueText, StringComparer.Ordinal))
                {
                    int[] counts = group.Select(method => method.ParameterList.Parameters.Count).ToArray();

                    Assert.That(counts, Is.Ordered, $"{source}: overloads of '{group.Key}' must be ordered by parameter count.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenPropertiesSeparateFromAdjacentMembersByOneBlankLine()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                IEnumerable<PropertyDeclarationSyntax> crowdedProperties = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<PropertyDeclarationSyntax>()
                    .Where(property => property.Parent is TypeDeclarationSyntax type && HasAdjacentSiblingWithoutBlankLine(type, property));

                Assert.That(crowdedProperties.Select(property => property.Identifier.ValueText), Is.Empty, $"{source}: properties must be separated from adjacent members by one blank line.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static int GetFieldOrder(FieldDeclarationSyntax field)
        {
            bool isConstant = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword));
            bool isStatic = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword));
            bool isReadOnly = field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword));

            if (isConstant)
            {
                return 0;
            }

            if (isStatic && isReadOnly)
            {
                return 1;
            }

            if (isStatic)
            {
                return 2;
            }

            if (isReadOnly)
            {
                return 3;
            }

            return 4;
        }

        private static bool HasAdjacentSiblingWithoutBlankLine(TypeDeclarationSyntax type, PropertyDeclarationSyntax property)
        {
            int index = type.Members.IndexOf(property);

            if (index <= 0)
            {
                return false;
            }

            MemberDeclarationSyntax previous = type.Members[index - 1];
            int previousEndLine = previous.GetLastToken().GetLocation().GetLineSpan().EndLinePosition.Line;
            int propertyStartLine = property.GetFirstToken().GetLocation().GetLineSpan().StartLinePosition.Line;

            return propertyStartLine - previousEndLine < 2;
        }
    }
}