using System;

using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies the parsing of the image manifest layers.
    /// </summary>
    [TestFixture]
    public sealed class RegistryClientTests
    {
        private const string ManifestPayload = """
            {
              "schemaVersion": 2,
              "layers": [
                {
                  "mediaType": "application/vnd.oci.image.layer.v1.tar+gzip",
                  "digest": "sha256:b89cf3ec7a3ed3a58015edd6724125187f0d284147e09b5739b511c74222b2a4",
                  "size": 30138610
                },
                {
                  "mediaType": "application/vnd.oci.image.layer.v1.tar+gzip",
                  "digest": "sha256:0d86a64b6c434920fee1f9a78e5c8337096e99466e0ee5ac5a405b9a8ce5d418",
                  "size": 3289
                }
              ]
            }
            """;

        [Test]
        public void ParseLayers_ReadsEveryLayerInOrder()
        {
            System.Collections.Generic.IReadOnlyList<ImageLayer> layers =
                RegistryClient.ParseLayers(ManifestPayload);

            Assert.Multiple(() =>
            {
                Assert.That(layers, Has.Count.EqualTo(2));
                Assert.That(layers[0].Size, Is.EqualTo(30138610));
                Assert.That(layers[1].Size, Is.EqualTo(3289));
                Assert.That(
                    layers[0].Digest,
                    Is.EqualTo("sha256:b89cf3ec7a3ed3a58015edd6724125187f0d284147e09b5739b511c74222b2a4"));
            });
        }

        [Test]
        public void ParseLayers_RejectsAManifestWithoutLayers()
            => Assert.That(
                () => RegistryClient.ParseLayers("{ \"layers\": [] }"),
                Throws.TypeOf<InvalidOperationException>());

        [Test]
        public void ParseLayers_RejectsAMalformedPayload()
            => Assert.That(
                () => RegistryClient.ParseLayers("{ not json"),
                Throws.TypeOf<InvalidOperationException>());
    }
}