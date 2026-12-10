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
    /// Verifies class, interface, and member declaration conventions.
    /// </summary>
    [TestFixture]
    public sealed class TypeDeclarationConventionTests
    {
        [Test]
        public void GivenProductionSources_WhenChecked_ThenConcreteClassesAreSealed()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                ClassDeclarationSyntax[] unsealedClasses = CSharpSyntaxTree
                    .ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source))
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Where(type => type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.StaticKeyword) || modifier.IsKind(SyntaxKind.AbstractKeyword)) is false)
                    .Where(type => type.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.SealedKeyword)) is false)
                    .ToArray();

                Assert.That(unsealedClasses.Select(type => type.Identifier.ValueText), Is.Empty, $"{source}: concrete classes must be sealed.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenStaticFieldsPrecedeInstanceFields()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                int[] orders = CSharpSyntaxTree
                    .ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source))
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<FieldDeclarationSyntax>()
                    .Select(GetFieldGroup)
                    .ToArray();

                Assert.That(orders, Is.Ordered, $"{source}: constants, static readonly, static, and instance fields must be grouped in that order.");
            }
        }

        private static int GetFieldGroup(FieldDeclarationSyntax field)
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

        [Test]
        public void GivenProductionSources_WhenChecked_ThenInterfacesDeclareOnlySignatures()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                MethodDeclarationSyntax[] implemented = CSharpSyntaxTree
                    .ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source))
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<MethodDeclarationSyntax>()
                    .Where(method => method.Parent is InterfaceDeclarationSyntax)
                    .Where(method => method.Body is not null || method.ExpressionBody is not null)
                    .ToArray();

                Assert.That(implemented.Select(method => method.Identifier.ValueText), Is.Empty, $"{source}: interface members must be signatures only.");
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenMemberOrderIsFieldsPropertiesEventsConstructorsMethods()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                IEnumerable<TypeDeclarationSyntax> types = CSharpSyntaxTree
                    .ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source))
                    .GetRoot()
                    .DescendantNodes()
                    .OfType<TypeDeclarationSyntax>()
                    .Where(type => type is not InterfaceDeclarationSyntax)
                    .Where(type => type.Members.OfType<ConstructorDeclarationSyntax>().Any() || type.Members.OfType<MethodDeclarationSyntax>().Any());

                foreach (TypeDeclarationSyntax type in types)
                {
                    int[] orders = type.Members.Select(GetMemberOrder).Where(order => order >= 0).ToArray();

                    Assert.That(orders, Is.Ordered, $"{source}: members of '{type.Identifier.ValueText}' must follow the prescribed order.");
                }
            }
        }

        [Test]
        public void GivenProductionSources_WhenChecked_ThenUsingDirectivesAreOutsideTheNamespaceAndAlphabetised()
        {
            foreach (string source in ArchitectureResources.GetPaths(ArchitectureResources.ProductionSourcePrefix))
            {
                SyntaxNode root = CSharpSyntaxTree.ParseText(ArchitectureResources.Read(ArchitectureResources.ProductionSourcePrefix, source)).GetRoot();

                BaseNamespaceDeclarationSyntax[] namespaces = root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>().ToArray();

                Assert.That(namespaces, Is.Not.Empty, $"{source}: a namespace is required.");

                Assert.That(namespaces[0].ChildNodes().OfType<UsingDirectiveSyntax>(), Is.Empty, $"{source}: usings must be outside the namespace.");

                string[] usings = root.ChildNodes().OfType<UsingDirectiveSyntax>().Select(directive => directive.Name!.ToString()).ToArray();

                if (usings.Length == 0)
                {
                    continue;
                }

                string[][] groups = usings
                    .GroupBy(name => GetUsingGroup(name))
                    .Select(group => group.OrderBy(name => name, StringComparer.Ordinal).ToArray())
                    .ToArray();

                Assert.That(groups, Is.Not.Empty, $"{source}: using directives are required.");

                Assert.That(usings, Is.EqualTo(groups.SelectMany(group => group).ToArray()), $"{source}: using directives must be alphabetised within each group.");
            }
        }

        private static string GetUsingGroup(string name)
        {
            if (name.StartsWith("System", StringComparison.Ordinal))
            {
                return "0-System";
            }

            if (name.StartsWith("Microsoft", StringComparison.Ordinal))
            {
                return "1-Microsoft";
            }

            if (name.StartsWith("HoneyGainGatherer", StringComparison.Ordinal))
            {
                return "3-HoneyGainGatherer";
            }

            return string.Concat("2-", name.Split('.')[0]);
        }

        private static int GetMemberOrder(MemberDeclarationSyntax member)
            => member switch
            {
                FieldDeclarationSyntax => 0,
                PropertyDeclarationSyntax => 1,
                EventFieldDeclarationSyntax => 2,
                ConstructorDeclarationSyntax => 3,
                MethodDeclarationSyntax => 4,
                _ => -1
            };
    }
}