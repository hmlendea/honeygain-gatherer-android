using HoneyGainGatherer.Core.Registry;

using NUnit.Framework;

namespace HoneyGainGatherer.Core.IntegrationTests.Registry
{
    /// <summary>
    /// Exercises layer media-type classification through the registry boundary.
    /// </summary>
    [TestFixture]
    public sealed class LayerMediaTypeIntegrationTests
    {
        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip")]
        [TestCase("application/vnd.oci.image.layer.v1.tar.gzip")]
        public void GivenAGzipMediaType_WhenClassifying_ThenTheLayerIsCompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.True);

        [TestCase("application/vnd.oci.image.layer.v1.tar")]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar")]
        public void GivenAnUncompressedTarMediaType_WhenClassifying_ThenTheLayerIsUncompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.True);

        [TestCase("application/vnd.oci.image.layer.v1.tar+gzip")]
        [TestCase("application/vnd.oci.image.layer.v1.tar.gzip")]
        public void GivenAGzipMediaType_WhenClassifyingAsTar_ThenTheLayerIsNotUncompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.False);

        [TestCase("application/vnd.oci.image.layer.v1.tar")]
        [TestCase("application/vnd.docker.image.rootfs.diff.tar")]
        public void GivenAnUncompressedMediaType_WhenClassifyingAsGzip_ThenTheLayerIsNotCompressed(string mediaType)
            => Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);

        [TestCase(null)]
        [TestCase("")]
        [TestCase(" ")]
        public void GivenAnEmptyMediaType_WhenClassifying_ThenNeitherLayerKindIsReported(string? mediaType)
        {
            Assert.Multiple(() =>
            {
                Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);
                Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.False);
            });
        }

        [Test]
        public void GivenAnUnknownMediaType_WhenClassifying_ThenNeitherLayerKindIsReported()
        {
            const string mediaType = "application/octet-stream";

            Assert.Multiple(() =>
            {
                Assert.That(LayerMediaTypeExtensions.IsGzipCompressed(mediaType), Is.False);
                Assert.That(LayerMediaTypeExtensions.IsUncompressedTar(mediaType), Is.False);
            });
        }

        [Test]
        public void GivenAGzipMediaTypeWithUpperCaseSuffix_WhenClassifying_ThenItIsNotNormalisedImplicitly()
            => Assert.That(
                LayerMediaTypeExtensions.IsGzipCompressed("application/vnd.oci.image.layer.v1.tar+GZIP"),
                Is.False);

        [Test]
        public void GivenAMediaTypeWithParameters_WhenClassifying_ThenTheParameterPreventsAFalsePositive()
            => Assert.That(
                LayerMediaTypeExtensions.IsGzipCompressed("application/vnd.oci.image.layer.v1.tar+gzip; charset=binary"),
                Is.False);
    }
}
