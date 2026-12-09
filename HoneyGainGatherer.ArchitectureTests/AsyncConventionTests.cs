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
    /// Verifies asynchronous declaration and cancellation conventions.
    /// </summary>
    [TestFixture]
    public sealed class AsyncConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingAsyncDeclarations_ThenNoAsyncVoidAndNoBlockingOrCancellationMisuse()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                MethodDeclarationSyntax[] asyncVoid = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)))
                    .Where(method => method.ReturnType is PredefinedTypeSyntax predefined && predefined.Keyword.IsKind(SyntaxKind.VoidKeyword))
                    .ToArray();

                MethodDeclarationSyntax[] asyncWithoutAwait = root.DescendantNodes().OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.AsyncKeyword)))
                    .Where(method => method.DescendantNodes().OfType<AwaitExpressionSyntax>().Any() is false)
                    .ToArray();

                IEnumerable<ParameterSyntax> misplacedTokens = root.DescendantNodes().OfType<BaseMethodDeclarationSyntax>()
                    .Where(method => method.ParameterList.Parameters.Count > 0)
                    .Where(method => method.ParameterList.Parameters.Take(method.ParameterList.Parameters.Count - 1).Any(IsCancellationToken))
                    .SelectMany(method => method.ParameterList.Parameters)
                    .Where(IsCancellationToken)
                    .Where(parameter => parameter.Parent is ParameterListSyntax list && list.Parameters.IndexOf(parameter) != list.Parameters.Count - 1);

                Assert.That(asyncVoid.Select(method => method.Identifier.ValueText), Is.Empty, $"{source}: async methods must not return void.");
                Assert.That(asyncWithoutAwait.Select(method => method.Identifier.ValueText), Is.Empty, $"{source}: async methods must await their work.");
                Assert.That(misplacedTokens.Select(parameter => parameter.Identifier.ValueText), Is.Empty, $"{source}: CancellationToken must be the last parameter.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);

        private static bool IsCancellationToken(ParameterSyntax parameter)
            => parameter.Type is not null && string.Equals(parameter.Type.ToString(), "CancellationToken", StringComparison.Ordinal);
    }
}
