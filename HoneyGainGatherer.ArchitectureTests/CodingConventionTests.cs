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
    /// Verifies mechanically decidable source-level C# coding rules.
    /// </summary>
    [TestFixture]
    public sealed class CodingConventionTests
    {
        private static IEnumerable<string> ProductionSources
            => ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix);

        [Test]
        public void GivenProductionSources_WhenChecked_ThenExplicitTypesAndNoForbiddenExpressionsAreUsed()
        {
            foreach (string source in ProductionSources)
            {
                SyntaxNode root = Parse(source).GetRoot();

                Assert.That(root.DescendantNodes().OfType<VariableDeclarationSyntax>().Where(declaration => declaration.Type.IsVar), Is.Empty, $"{source}: var is forbidden.");
                Assert.That(root.DescendantNodes().OfType<ConditionalExpressionSyntax>(), Is.Empty, $"{source}: ternaries are forbidden.");
                Assert.That(root.DescendantNodes().Where(node => node.IsKind(SyntaxKind.TupleType) || node.IsKind(SyntaxKind.TupleExpression)), Is.Empty, $"{source}: tuples are forbidden.");
                Assert.That(root.DescendantNodes().OfType<GlobalStatementSyntax>(), Is.Empty, $"{source}: top-level statements are forbidden.");
                Assert.That(root.DescendantNodes().OfType<TypeDeclarationSyntax>().Where(type => type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PartialKeyword))), Is.Empty, $"{source}: partial types are forbidden.");
                Assert.That(root.DescendantNodes().OfType<AccessorDeclarationSyntax>().Where(accessor => accessor.IsKind(SyntaxKind.InitAccessorDeclaration)), Is.Empty, $"{source}: init accessors are forbidden.");
                Assert.That(root.DescendantNodes().OfType<ParameterSyntax>().Where(parameter => parameter.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.RefKeyword) || modifier.IsKind(SyntaxKind.OutKeyword))), Is.Empty, $"{source}: ref and out parameters are forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenControlFlowBodiesAreBracedAndMethodsHaveAtMostSevenParameters()
        {
            foreach (string source in ProductionSources)
            {
                SyntaxNode root = Parse(source).GetRoot();

                Assert.That(root.DescendantNodes().OfType<IfStatementSyntax>().Where(statement => statement.Statement is not BlockSyntax), Is.Empty, $"{source}: if bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<ForEachStatementSyntax>().Where(statement => statement.Statement is not BlockSyntax), Is.Empty, $"{source}: foreach bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<ForStatementSyntax>().Where(statement => statement.Statement is not BlockSyntax), Is.Empty, $"{source}: for bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<WhileStatementSyntax>().Where(statement => statement.Statement is not BlockSyntax), Is.Empty, $"{source}: while bodies need braces.");
                Assert.That(root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>().Where(method => method.ParameterList.Parameters.Count > 7), Is.Empty, $"{source}: methods need at most seven parameters.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenNullPatternMatchingAndBareRethrowsAreUsed()
        {
            foreach (string source in ProductionSources)
            {
                SyntaxNode root = Parse(source).GetRoot();

                Assert.That(
                    root.DescendantNodes().OfType<BinaryExpressionSyntax>()
                        .Where(expression => expression.IsKind(SyntaxKind.EqualsExpression) || expression.IsKind(SyntaxKind.NotEqualsExpression))
                        .Where(expression => expression.Left.IsKind(SyntaxKind.NullLiteralExpression) || expression.Right.IsKind(SyntaxKind.NullLiteralExpression)),
                    Is.Empty,
                    $"{source}: use is null or is not null.");

                Assert.That(
                    root.DescendantNodes().OfType<BinaryExpressionSyntax>().Where(expression => expression.IsKind(SyntaxKind.CoalesceExpression)),
                    Is.Empty,
                    $"{source}: ?? is forbidden.");

                Assert.That(
                    root.DescendantNodes().OfType<CatchClauseSyntax>()
                        .Where(clause => clause.Declaration is not null)
                        .SelectMany(clause => clause.Block.DescendantNodes().OfType<ThrowStatementSyntax>()
                            .Where(statement => statement.Expression is IdentifierNameSyntax identifier &&
                                string.Equals(identifier.Identifier.ValueText, clause.Declaration!.Identifier.ValueText, StringComparison.Ordinal))),
                    Is.Empty,
                    $"{source}: rethrows must use bare throw;.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenBuiltInAliasesAndNoPublicConstantsAreUsed()
        {
            string[] forbiddenAliases = ["String", "Int32", "Int64", "Boolean", "Object", "Byte", "Char", "Double", "Single", "Decimal"];

            foreach (string source in ProductionSources)
            {
                SyntaxNode root = Parse(source).GetRoot();

                string[] aliases = root.DescendantNodes()
                    .OfType<IdentifierNameSyntax>()
                    .Where(identifier => identifier.Parent is not MemberAccessExpressionSyntax)
                    .Where(identifier => identifier.Ancestors().OfType<UsingDirectiveSyntax>().Any() is false)
                    .Select(identifier => identifier.Identifier.ValueText)
                    .Where(name => forbiddenAliases.Contains(name, StringComparer.Ordinal))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

                Assert.That(aliases, Is.Empty, $"{source}: use built-in aliases.");
                Assert.That(root.DescendantNodes().OfType<FieldDeclarationSyntax>().Where(field => field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword) && field.Modifiers.Any(other => other.IsKind(SyntaxKind.ConstKeyword)))), Is.Empty, $"{source}: public const is forbidden.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenExpressionBodiedSingleStatementMethodsAreUsed()
        {
            foreach (string source in ProductionSources)
            {
                MethodDeclarationSyntax[] wrappedSingleStatements = Parse(source).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.ExpressionBody is null)
                    .Where(method => method.Body is not null && method.Body.Statements.Count == 1)
                    .Where(method => method.Body!.Statements[0] is ReturnStatementSyntax or ExpressionStatementSyntax)
                    .ToArray();

                Assert.That(wrappedSingleStatements.Select(method => method.Identifier.ValueText), Is.Empty, $"{source}: single-statement methods must use an expression body.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}
