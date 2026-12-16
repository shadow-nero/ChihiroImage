using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace ChihiroImage.Imaging;

internal static class PngWriter
{
    private static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };

    private const int MaxChunkSize = 1024 * 1024;

    internal static void Save(string path, byte[] rgba, int width, int height, CompressionLevel compression = CompressionLevel.Optimal)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        int stride = checked(width * 4);
        int expectedSize = checked(stride * height);

        if (rgba.Length != expectedSize) throw new ArgumentException("Input must contain width * height * 4 RGBA8888 bytes.", nameof(rgba));

        using var stream = File.Create(path);

        stream.Write(Signature);
        WriteHeader(stream, width, height);
        WriteImageData(stream, CompressPixels(rgba, width, height, compression));
        WriteChunk(stream, "IEND", ReadOnlySpan<byte>.Empty);
    }

    private static void WriteHeader(System.IO.Stream stream, int width, int height)
    {
        byte[] header = new byte[13];

        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0, 4), width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4, 4), height);

        header[8] = 8;  // 8 bits per channel
        header[9] = 6;  // RGBA
        header[10] = 0; // Deflate compression
        header[11] = 0; // PNG filtering method
        header[12] = 0; // No interlacing

        WriteChunk(stream, "IHDR", header);
    }

    private static byte[] CompressPixels(byte[] rgba, int width, int height, CompressionLevel compression)
    {
        int stride = checked(width * 4);
        byte[] row = new byte[checked(stride + 1)];

        row[0] = 0; // PNG filter: None

        using var compressed = new MemoryStream();

        using (var zlib = new ZLibStream(compressed, compression, leaveOpen: true))
        {
            for (int y = 0; y < height; y++)
            {
                Buffer.BlockCopy(rgba, y * stride, row, 1, stride);
                zlib.Write(row);
            }
        }

        return compressed.ToArray();
    }

    private static void WriteImageData(System.IO.Stream stream, byte[] data)
    {
        for (int offset = 0; offset < data.Length; offset += MaxChunkSize)
        {
            int length = Math.Min(MaxChunkSize, data.Length - offset);
            WriteChunk(stream, "IDAT", data.AsSpan(offset, length));
        }
    }

    private static void WriteChunk(System.IO.Stream stream, string type, ReadOnlySpan<byte> data)
    {
        byte[] name = System.Text.Encoding.ASCII.GetBytes(type);

        if (name.Length != 4) throw new ArgumentException("PNG chunk types must contain four ASCII bytes.", nameof(type));

        Span<byte> length = stackalloc byte[4];

        BinaryPrimitives.WriteUInt32BigEndian(length, checked((uint)data.Length));

        stream.Write(length);
        stream.Write(name);
        stream.Write(data);

        uint crc = 0xFFFFFFFF;

        foreach (byte value in name)
            crc = UpdateCrc(crc, value);

        foreach (byte value in data)
            crc = UpdateCrc(crc, value);

        Span<byte> checksum = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(checksum, ~crc);
        stream.Write(checksum);
    }

    private static uint UpdateCrc(uint crc, byte value)
    {
        crc ^= value;
        for (int i = 0; i < 8; i++)
        {
            crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
        }
        return crc;
    }
}
