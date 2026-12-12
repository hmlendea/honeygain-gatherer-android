using System.Collections.Generic;

using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies the default state and value semantics of registry models.
    /// </summary>
    [TestFixture]
    public sealed class ManifestModelTests
    {
        [Test]
        public void GivenAFreshImageLayer_WhenInspecting_ThenTheTextFieldsAreBlankAndTheSizeIsZero()
        {
            ImageLayer layer = new();

            Assert.Multiple(() =>
            {
                Assert.That(layer.MediaType, Is.Empty);
                Assert.That(layer.Digest, Is.Empty);
                Assert.That(layer.Size, Is.Zero);
            });
        }

        [Test]
        public void GivenAFreshImageManifest_WhenInspecting_ThenLayersAreMutableAndConfigIsAbsent()
        {
            ImageManifest manifest = new();
            manifest.Layers.Add(new ImageLayer { Digest = "sha256:abc" });

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Layers, Has.Count.EqualTo(1));
                Assert.That(manifest.Config, Is.Null);
            });
        }

        [Test]
        public void GivenAFreshManifestList_WhenInspecting_ThenTheManifestCollectionIsEmpty()
        {
            ManifestList list = new();

            Assert.That(list.Manifests, Is.Empty);
        }

        [Test]
        public void GivenAFreshManifestListEntry_WhenInspecting_ThenPlatformIsAbsentAndTextFieldsAreBlank()
        {
            ManifestListEntry entry = new();

            Assert.Multiple(() =>
            {
                Assert.That(entry.MediaType, Is.Empty);
                Assert.That(entry.Digest, Is.Empty);
                Assert.That(entry.Platform, Is.Null);
            });
        }

        [Test]
        public void GivenAFreshManifestPlatform_WhenInspecting_ThenArchitectureAndOperatingSystemAreBlank()
        {
            ManifestPlatform platform = new();

            Assert.Multiple(() =>
            {
                Assert.That(platform.Architecture, Is.Empty);
                Assert.That(platform.OperatingSystem, Is.Empty);
                Assert.That(platform.Variant, Is.Null);
            });
        }

        [Test]
        public void GivenAManifestWithLayers_WhenReplacingTheLayerList_ThenTheReplacementIsUsed()
        {
            ImageLayer layer = new() { Digest = "sha256:abc" };
            ImageManifest manifest = new()
            {
                Layers = new List<ImageLayer> { layer }
            };

            Assert.That(manifest.Layers[0], Is.SameAs(layer));
        }

        [Test]
        public void GivenAResolvedManifest_WhenInspecting_ThenEveryConstructorValueIsRetained()
        {
            ResolvedImageManifest manifest = new("latest", "sha256:abc", "{\"layers\":[]}", true);

            Assert.Multiple(() =>
            {
                Assert.That(manifest.Reference, Is.EqualTo("latest"));
                Assert.That(manifest.Digest, Is.EqualTo("sha256:abc"));
                Assert.That(manifest.Payload, Is.EqualTo("{\"layers\":[]}"));
                Assert.That(manifest.IsPlatformSpecific, Is.True);
            });
        }

        [Test]
        public void GivenTwoResolvedManifestsWithTheSameValues_WhenComparing_ThenTheyAreEqual()
        {
            ResolvedImageManifest first = new("latest", "sha256:abc", "payload", false);
            ResolvedImageManifest second = new("latest", "sha256:abc", "payload", false);

            Assert.That(first, Is.EqualTo(second));
        }
    }
}
