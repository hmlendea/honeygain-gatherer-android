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
    /// Verifies mapping-extension and enumeration conventions.
    /// </summary>
    [TestFixture]
    public sealed class MappingConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenCheckingMapping_ThenMappingMethodsLiveOnlyInMappingExtensions()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = Parse(source).GetRoot();

                MethodDeclarationSyntax[] mappingMethods = root.DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Identifier.ValueText.StartsWith("To", StringComparison.Ordinal))
                    .Where(method => method.Parent is ClassDeclarationSyntax declaringClass &&
                        declaringClass.Identifier.ValueText.EndsWith("MappingExtensions", StringComparison.Ordinal) is false)
                    .Where(method => method.ParameterList.Parameters.Count == 1)
                    .ToArray();

                Assert.That(
                    mappingMethods.Select(method => method.Identifier.ValueText),
                    Is.Empty,
                    $"{source}: mapping methods must live in a dedicated *MappingExtensions file.");
            }
        }

        [Test]
        public void GivenMappingExtensionFiles_WhenChecked_ThenTheyUseTheMappingConventions()
        {
            string[] mappingSources = ArchitectureResources
                .GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => path.EndsWith("MappingExtensions.cs", StringComparison.Ordinal))
                .ToArray();

            foreach (string source in mappingSources)
            {
                ClassDeclarationSyntax[] mappingClasses = Parse(source).GetRoot()
                    .DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .ToArray();

                Assert.That(mappingClasses, Has.Length.EqualTo(1), $"{source}: one mapping class per file is required.");

                Assert.That(
                    mappingClasses[0].Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword)),
                    Is.True,
                    $"{source}: mapping classes must be static.");

                Assert.That(
                    mappingClasses[0].Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.InternalKeyword)),
                    Is.True,
                    $"{source}: mapping classes must be internal.");

                Assert.That(
                    Parse(source).GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()
                        .Select(declaration => declaration.Name.ToString())
                        .Any(name => name.EndsWith(".Mapping", StringComparison.Ordinal)),
                    Is.True,
                    $"{source}: mapping extensions must live under the singular '.Mapping' namespace.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenCheckingEnumerations_ThenNoEnumerationNamespaceIsUsed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                Assert.That(
                    Parse(source).GetRoot().DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>()
                        .Select(declaration => declaration.Name.ToString())
                        .Where(name => name.EndsWith(".Enums", StringComparison.Ordinal) ||
                            name.EndsWith(".Enumerations", StringComparison.Ordinal)),
                    Is.Empty,
                    $"{source}: enumerations must be colocated with their domain.");
            }
        }

        [Test]
        public void GivenEnumerationClasses_WhenChecked_ThenTheyFollowTheEnumerationClassContract()
        {
            string[] enumerationClasses = ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix)
                .Where(path => ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                    .Contains(": Operation", StringComparison.Ordinal) ||
                    ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, path)
                        .Contains(": LogInfoKey", StringComparison.Ordinal))
                .ToArray();

            foreach (string source in enumerationClasses)
            {
                ClassDeclarationSyntax declaringClass = Parse(source).GetRoot()
                    .DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .First();

                Assert.That(
                    declaringClass.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.SealedKeyword)),
                    Is.True,
                    $"{source}: enumeration classes must be sealed.");

                ConstructorDeclarationSyntax[] constructors = declaringClass.Members
                    .OfType<ConstructorDeclarationSyntax>()
                    .ToArray();

                Assert.That(constructors, Is.Not.Empty, $"{source}: enumeration classes need a constructor.");

                Assert.That(
                    constructors.All(constructor => constructor.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PrivateKeyword))),
                    Is.True,
                    $"{source}: enumeration-class constructors must be private.");
            }
        }

        private static SyntaxTree Parse(string source)
            => CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source), path: source);
    }
}