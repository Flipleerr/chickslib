using ChicksLib.IO;
using ChicksLib.Archives.Utilities;
using System.IO.Compression;

namespace ChicksLib.Archives;

public class InfiniZip
{
    public static void ExtractZip(Stream stream)
    {
        var reader = new EndianBinaryReader(stream, Endianness.LittleEndian);
        var entries = ZipRecord.ParseCentralDirectory(stream);

        foreach (var (entry, index) in entries.Select((e, i) => (e, i)))
        {
            stream.Seek(entry.LocalHeaderOffset, SeekOrigin.Begin);

            var localHeaderSig = reader.ReadUInt32();
            reader.ReadBytes(22);

            var fileNameLength = reader.ReadInt16();
            var extraFieldLength = reader.ReadInt16();

            reader.ReadBytes(fileNameLength + extraFieldLength);

            var compressedData = reader.ReadBytes((int)entry.CompressedSize);

            byte[]? decompressed = null;

            try
            {
                using var compressedStream = new MemoryStream(compressedData);
                using var zlibStream = new ZLibStream(compressedStream, CompressionMode.Decompress);
                using var output = new MemoryStream();
                zlibStream.CopyTo(output);
                decompressed = output.ToArray();

                if (decompressed.Length != entry.UncompressedSize)
                    decompressed = null;
            }
            catch { decompressed = null; }

            if (decompressed == null)
            {
                try
                {
                    using var compressedStream = new MemoryStream(compressedData);
                    using var deflateStream = new DeflateStream(compressedStream, CompressionMode.Decompress);
                    using var output = new MemoryStream();
                    deflateStream.CopyTo(output);
                    decompressed = output.ToArray();

                    if (decompressed.Length != entry.UncompressedSize)
                        decompressed = null;
                }
                catch { decompressed = null; }
            }

            if (decompressed == null)
                throw new InvalidDataException($"Could not decompress {entry.FileName}");

            Console.WriteLine($"Successfully extracted {entry.FileName} ({decompressed.Length} bytes)");

            var directory = Path.GetDirectoryName(entry.FileName);

            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Console.WriteLine($"Creating directory: {directory}");
                Directory.CreateDirectory(directory);
            }

            File.WriteAllBytes(entry.FileName, decompressed);
        }
    }

    // credit to TKFRvision for the original python implementation (https://github.com/TKFRvisionOfficial/Cars2TheVideoGameModding/blob/main/src/c2ditools/archives/why.py)
    public static void WriteZip(string FileName, string DirectoryName)
    {
        var entries = Directory.EnumerateFileSystemEntries(DirectoryName);
        // first write temporary standard MD5 zip
        using (var fileStream = File.Open(FileName, FileMode.Create))
        {
            foreach (var entry in entries)
            {
                Console.WriteLine(entry);
            }
            using (var writer = new BinaryWriter(fileStream))
            {
                
            }
        }
    }
}