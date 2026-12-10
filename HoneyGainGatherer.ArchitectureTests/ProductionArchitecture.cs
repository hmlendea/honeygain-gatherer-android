using System;
using System.Linq;
using System.Reflection;

using ArchUnitNET.Domain;
using ArchUnitNET.Loader;

using HoneyGainGatherer.Core.Configuration;

using NUnit.Framework;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

using ReflectionAssembly = System.Reflection.Assembly;

namespace HoneyGainGatherer.ArchitectureTests
{
    /// <summary>
    /// Loads the platform-independent production architecture once for all compiled rules.
    /// </summary>
    internal static class ProductionArchitecture
    {
        /// <summary>
        /// Gets the core production assembly.
        /// </summary>
        internal static ReflectionAssembly CoreAssembly { get; } = typeof(GathererSettings).Assembly;

        /// <summary>
        /// Gets the loaded core architecture.
        /// </summary>
        internal static Architecture CoreModel { get; } = new ArchLoader()
            .LoadAssemblies(CoreAssembly)
            .Build();

        /// <summary>
        /// Gets all core production types.
        /// </summary>
        internal static IObjectProvider<IType> CoreTypes { get; } = Types()
            .That()
            .ResideInAssembly(CoreAssembly)
            .As("HoneyGainGatherer.Core production types");

        /// <summary>
        /// Verifies that a compiled selector is not vacuous.
        /// </summary>
        internal static void AssertTypesExist(IObjectProvider<IType> selection, string boundary)
            => Assert.That(
                selection.GetObjects(CoreModel),
                Is.Not.Empty,
                string.Concat("The ", boundary, " selector must match at least one production type."));
    }
}
