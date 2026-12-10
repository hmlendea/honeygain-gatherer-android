using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.UnitTests.Registry
{
    /// <summary>
    /// Verifies the classification of the layer media types.
    /// </summary>
    [TestFixture]
    public sealed class LayerMediaTypeExtensionsTests
    {
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip", ExpectedResult = true)]
        [TestCase("application/vnd.oci.image.layer.v1.tar", ExpectedResult = false)]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar", ExpectedResult = false)]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar.gzip", ExpectedResult = true)]
        public bool GivenAMediaType_WhenCheckingGzipCompression_ThenTheCompressionIsClassified(string mediaType)
            => LayerMediaTypeExtensions.IsGzipCompressed(mediaType);

        [TestCase("application/vnd.oci.image.layer.v1.tar", ExpectedResult = true)]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar", ExpectedResult = true)]
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip", ExpectedResult = false)]
        public bool GivenAMediaType_WhenCheckingForAnUncompressedTar_ThenTheArchiveTypeIsClassified(string mediaType)
            => LayerMediaTypeExtensions.IsUncompressedTar(mediaType);

        [Test]
        public void GivenAnAbsentMediaType_WhenCheckingGzipCompression_ThenTheLayerIsTreatedAsUncompressed()
            => Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(null), Is.False);
    }
}