using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies media-type classification for malformed and near-match values.
    /// </summary>
    [TestFixture]
    public sealed class LayerMediaTypeExtensionsEdgeCaseTests
    {
        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void GivenABlankMediaType_WhenCheckingGzipCompression_ThenItIsReportedUncompressed(string? mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);

        [TestCase("APPLICATION/VND.OCI.IMAGE.LAYER.V1.TAR+GZIP")]
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip ")]
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip; charset=utf-8")]
        public void GivenANonExactGzipMediaType_WhenCheckingGzipCompression_ThenItIsReportedUncompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);

        [TestCase("")]
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip")]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar.gzip")]
        [TestCase(null)]
        public void GivenANonTarMediaType_WhenCheckingForAnUncompressedTar_ThenItIsReportedAsNotTar(string? mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.False);

        [Test]
        public void GivenAnOciTarMediaType_WhenCheckingBothClassifications_ThenOnlyTheTarClassificationMatches()
        {
            const string mediaType = "application/vnd.oci.image.layer.v1.tar";

            Assert.Multiple(() =>
            {
                Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.True);
                Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);
            });
        }
    }
}
