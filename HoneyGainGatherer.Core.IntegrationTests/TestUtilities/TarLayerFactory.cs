using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace HoneyGainGatherer.Core.IntegrationTests.TestUtilities
{
    /// <summary>
    /// Builds real tar and gzip layers for the extraction pipeline.
    /// </summary>
    internal static class TarLayerFactory
    {
        /// <summary>
        /// Builds an uncompressed tar layer from regular-file entries.
        /// </summary>
        /// <param name="entries">The name and content of every entry.</param>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTar(params (string Name, string Content)[] entries)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                foreach ((string name, string content) in entries)
                {
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                    {
                        DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content))
                    });
                }
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Compresses an existing layer with gzip.
        /// </summary>
        /// <param name="archive">The bytes of the uncompressed layer.</param>
        /// <returns>The bytes of the compressed layer.</returns>
        public static byte[] CreateGzip(byte[] archive)
        {
            using MemoryStream compressed = new();

            using (GZipStream gzip = new(compressed, CompressionMode.Compress, true))
            {
                gzip.Write(archive);
            }

            return compressed.ToArray();
        }

        /// <summary>
        /// Builds a gzip-compressed tar layer from regular-file entries.
        /// </summary>
        /// <param name="entries">The name and content of every entry.</param>
        /// <returns>The bytes of the compressed layer.</returns>
        public static byte[] CreateGzipLayer(params (string Name, string Content)[] entries)
            => CreateGzip(CreateTar(entries));

        /// <summary>
        /// Builds an uncompressed tar layer that holds one directory entry.
        /// </summary>
        /// <param name="name">The name of the directory.</param>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTarWithDirectory(string name)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.Directory, name));
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Builds an uncompressed tar layer that holds one hard link.
        /// </summary>
        /// <param name="linkName">The source that the hard link references.</param>
        /// <param name="entryName">The name of the link entry.</param>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTarWithHardLink(string linkName, string entryName)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.HardLink, entryName)
                {
                    LinkName = linkName
                });
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Builds an uncompressed tar layer that holds one symbolic link.
        /// </summary>
        /// <param name="linkName">The target that the symbolic link references.</param>
        /// <param name="entryName">The name of the link entry.</param>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTarWithSymbolicLink(string linkName, string entryName)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, entryName)
                {
                    LinkName = linkName
                });
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Builds an uncompressed tar layer that holds one file with an explicit mode.
        /// </summary>
        /// <param name="name">The name of the file.</param>
        /// <param name="content">The content of the file.</param>
        /// <param name="mode">The file mode to record.</param>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTarWithFileMode(string name, string content, UnixFileMode mode)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                {
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),
                    Mode = mode
                });
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Builds an uncompressed tar layer that holds one empty file.
        /// </summary>
        /// <param name="name">The name of the file.</param>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTarWithEmptyFile(string name)
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, name)
                {
                    DataStream = new MemoryStream()
                });
            }

            return stream.ToArray();
        }

        /// <summary>
        /// Builds an uncompressed tar layer that holds the special entry types of a container image.
        /// </summary>
        /// <returns>The bytes of the layer.</returns>
        public static byte[] CreateTarWithSpecialEntries()
        {
            using MemoryStream stream = new();

            using (TarWriter writer = new(stream, TarEntryFormat.Pax, true))
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.Fifo, "fifo"));
                writer.WriteEntry(new PaxTarEntry(TarEntryType.CharacterDevice, "character"));
                writer.WriteEntry(new PaxTarEntry(TarEntryType.BlockDevice, "block"));
            }

            return stream.ToArray();
        }
    }
}