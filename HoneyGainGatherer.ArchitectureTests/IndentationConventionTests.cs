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
    /// Verifies indentation, line-splitting, and expression-body layout conventions.
    /// </summary>
    [TestFixture]
    public sealed class IndentationConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenIndentationIsFourSpaceMultiplesWithoutTabs()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                string[] lines = ReadLines(source);

                Assert.That(lines.Where(line => line.Contains('\t')), Is.Empty, $"{source}: tabs are forbidden.");

                string[] misaligned = lines
                    .Where(line => line.TrimStart().Length > 0)
                    .Where(line => (line.Length - line.TrimStart().Length) % 4 != 0)
                    .ToArray();

                Assert.That(misaligned, Is.Empty, $"{source}: indentation must be a multiple of four spaces.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenLongConditionsBreakEveryClause()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                IEnumerable<IfStatementSyntax> longInlineConditions = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<IfStatementSyntax>()
                    .Where(statement => statement.Condition is BinaryExpressionSyntax binary &&
                        (binary.IsKind(SyntaxKind.LogicalAndExpression) || binary.IsKind(SyntaxKind.LogicalOrExpression)))
                    .Where(statement => IsSingleLine(statement.Condition) && GetConditionWidth(statement) > 72);

                Assert.That(longInlineConditions.Select(statement => statement.IfKeyword.ToString()), Is.Empty, $"{source}: conditions longer than 72 characters must break every clause.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenLogicalOperatorsTerminateTheLine()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                IEnumerable<SyntaxToken> leadingOperators = Parse(source)
                    .GetRoot()
                    .DescendantTokens()
                    .Where(token => token.IsKind(SyntaxKind.AmpersandAmpersandToken) || token.IsKind(SyntaxKind.BarBarToken))
                    .Where(token => token.GetLocation().GetLineSpan().StartLinePosition.Line != token.GetPreviousToken().GetLocation().GetLineSpan().EndLinePosition.Line);

                Assert.That(leadingOperators, Is.Empty, $"{source}: logical operators must end the line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenElseIfStaysOnOneLine()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                IEnumerable<ElseClauseSyntax> splitElseIf = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ElseClauseSyntax>()
                    .Where(clause => clause.Statement is IfStatementSyntax inner &&
                        inner.IfKeyword.GetLocation().GetLineSpan().StartLinePosition.Line != clause.ElseKeyword.GetLocation().GetLineSpan().StartLinePosition.Line);

                Assert.That(splitElseIf, Is.Empty, $"{source}: else if must stay on one line.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenExpressionBodyArrowsStartContinuationLines()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                IEnumerable<MethodDeclarationSyntax> arrowsAtLineEnd = Parse(source)
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.ExpressionBody is not null)
                    .Where(method => method.ExpressionBody!.ArrowToken.GetLocation().GetLineSpan().StartLinePosition.Line == method.ParameterList.GetLocation().GetLineSpan().EndLinePosition.Line)
                    .Where(method => method.ExpressionBody!.ArrowToken.GetLocation().GetLineSpan().StartLinePosition.Line != method.ExpressionBody.Expression.GetLocation().GetLineSpan().StartLinePosition.Line);

                Assert.That(arrowsAtLineEnd.Select(method => method.Identifier.ValueText), Is.Empty, $"{source}: a wrapped expression body must place the arrow at the start of the next line.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static string[] ReadLines(string source)
            => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)
                .Replace("\r\n", "\n", StringComparison.Ordinal)
                .Split('\n');

        private static bool IsSingleLine(SyntaxNode node)
            => node.GetLocation().GetLineSpan().StartLinePosition.Line == node.GetLocation().GetLineSpan().EndLinePosition.Line;

        private static int GetConditionWidth(IfStatementSyntax statement)
            => statement.IfKeyword.GetLocation().GetLineSpan().StartLinePosition.Character + statement.Condition.Span.Length;
    }
}