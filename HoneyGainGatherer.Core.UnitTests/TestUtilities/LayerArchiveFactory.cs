using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace HoneyGainGatherer.Core.UnitTests.TestUtilities
{
    /// <summary>
    /// Builds the OCI layer archives that the tests feed to the extractor.
    /// </summary>
    public static class LayerArchiveFactory
    {
        /// <summary>
        /// Builds a gzip-compressed tar layer that holds the entries.
        /// </summary>
        /// <param name="entries">The entries of the layer.</param>
        /// <returns>The compressed layer.</returns>
        public static byte[] CreateGzipLayer(params (string Name, string Content)[] entries)
        {
            byte[] archive = CreateLayer(entries);

            using MemoryStream compressedStream = new();

            using (GZipStream gzipStream = new(compressedStream, CompressionMode.Compress, true))
            {
                gzipStream.Write(archive);
            }

            return compressedStream.ToArray();
        }

        /// <summary>
        /// Builds an uncompressed tar layer that holds the entries.
        /// </summary>
        /// <param name="entries">The entries of the layer.</param>
        /// <returns>The layer.</returns>
        public static byte[] CreateLayer(params (string Name, string Content)[] entries)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                foreach ((string name, string content) in entries)
                {
                    PaxTarEntry entry = new(TarEntryType.RegularFile, name)
                    {
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content))
                    };

                    writer.WriteEntry(entry);
                }
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Builds a manifest list that offers one platform.
        /// </summary>
        /// <param name="architecture">The architecture of the offered platform.</param>
        /// <param name="digest">The digest of the platform manifest.</param>
        /// <returns>The manifest list payload.</returns>
        public static string CreateManifestList(string architecture, string digest)
            => $$"""
                {
                  "schemaVersion": 2,
                  "manifests": [
                    {
                      "mediaType": "application/vnd.oci.image.manifest.v1+json",
                      "digest": "{{digest}}",
                      "platform": { "architecture": "{{architecture}}", "os": "linux" }
                    }
                  ]
                }
                """;

        /// <summary>
        /// Builds a platform manifest that contains the layers.
        /// </summary>
        /// <param name="layers">The layers of the manifest.</param>
        /// <returns>The manifest payload.</returns>
        public static string CreatePlatformManifest(params (string Digest, long Size)[] layers)
        {
            StringBuilder builder = new();

            builder.Append("{\"schemaVersion\":2,\"layers\":[");

            for (int index = 0; index < layers.Length; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                builder.Append("{\"mediaType\":\"application/vnd.oci.image.layer.v1.tar+gzip\",\"digest\":\"");
                builder.Append(layers[index].Digest);
                builder.Append("\",\"size\":");
                builder.Append(layers[index].Size);
                builder.Append('}');
            }

            builder.Append("]}");

            return builder.ToString();
        }

        /// <summary>
        /// Builds an anonymous token response.
        /// </summary>
        /// <param name="token">The token to return.</param>
        /// <returns>The token payload.</returns>
        public static string CreateTokenPayload(string token)
            => string.Concat("{ \"token\": \"", token, "\" }");
    }
}