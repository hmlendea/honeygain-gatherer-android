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
    /// Verifies null, exception, and asynchronous error-handling conventions.
    /// </summary>
    [TestFixture]
    public sealed class ErrorHandlingConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingErrorHandling_ThenNullPatternsAndBareRethrowsAreUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                Assert.That(root.DescendantNodes().OfType<BinaryExpressionSyntax>()
                    .Where(expression => expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression))
                    .Where(expression => expression.Left.IsKind(SyntaxKind.NullLiteralExpression) || expression.Right.IsKind(SyntaxKind.NullLiteralExpression)), Is.Empty, $"{source}: use null patterns.");

                Assert.That(root.DescendantNodes().OfType<BinaryExpressionSyntax>().Where(expression => expression.IsKind(SyntaxKind.CoalesceExpression)), Is.Empty, $"{source}: ?? is forbidden.");

                Assert.That(root.DescendantNodes().OfType<CatchClauseSyntax>().Where(clause => clause.Block.Statements.Count == 0), Is.Empty, $"{source}: empty catches are forbidden.");

                IEnumerable<ThrowStatementSyntax> rethrows = root.DescendantNodes().OfType<CatchClauseSyntax>()
                    .Where(clause => clause.Declaration is not null)
                    .SelectMany(clause => clause.Block.DescendantNodes().OfType<ThrowStatementSyntax>()
                        .Where(statement => statement.Expression is IdentifierNameSyntax identifier && identifier.Identifier.ValueText == clause.Declaration!.Identifier.ValueText));

                Assert.That(rethrows, Is.Empty, $"{source}: caught exceptions must be rethrown with bare throw;.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
