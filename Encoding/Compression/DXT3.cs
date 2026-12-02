using System.Buffers.Binary;
using ChihiroImage.ChihiroImage.Encoding.Compression.CompressionHelpers;
using static ChihiroImage.Encoding.Compression.CompressionHelpers.DxtColorHelper;

namespace ChihiroImage;

public class DXT3Compression : ICompression
{
    public string Name => "DXT3";
    public int BlockWidth => 4;
    public int BlockHeight => 4;
    public int BytesPerBlock => 16;
    public int BitsPerPixel => 8;
    public int BytePerPixel => 8;
    public PixelFormatType Format => PixelFormatType.DXT3;

    public byte[] Encode(byte[] data, int width, int height, CompressionQuality quality)
    {
        int blocksX = (width + 3) / 4;
        int blocksY = (height + 3) / 4;
        byte[] output = new byte[blocksX * blocksY * BytesPerBlock];

        for (int by = 0; by < height; by += 4)
        {
            for (int bx = 0; bx < width; bx += 4)
            {
                ColorRgba32[,] block = PixelBlock4x4.GetBlockRGBA(data, width, height, bx, by);
                byte[] compressed = CompressBlock(block, quality);

                int blockX = bx / 4;
                int blockY = by / 4;
                int outIndex = (blockY * blocksX + blockX) * BytesPerBlock;
                Buffer.BlockCopy(compressed, 0, output, outIndex, BytesPerBlock);
            }
        }

        return output;
    }
    private byte[] CompressBlock(ColorRgba32[,] block, CompressionQuality quality)
    {
        var (colorA, colorB) = SelectEndpoints(block);
        return EncodeBlock(colorA, colorB, block, quality);
    }
    private byte[] EncodeBlock(ColorRgba32 colorA, ColorRgba32 colorB, ColorRgba32[,] block, CompressionQuality quality)
    {
        byte[] output = new byte[16];

        EncodeExplicitAlpha(block, output);
        EncodeFourColors(colorA, colorB, block, output, 8, quality);
        return output;
    }
    //public byte[] Decode(byte[] data, int width, int height) => DxtBlockCodec.Decode(data, width, height, DxtBlockCodec.DxtKind.Dxt3);

    public byte[] Decode(byte[] data, int width, int height)
    {
        if (data == null) throw new ArgumentNullException(nameof(data));
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width));

        int blocksX = (width + 3) / 4;
        int blocksY = (height + 3) / 4;
        int required = checked(blocksX * blocksY * BytesPerBlock);

        if (data.Length < required) throw new ArgumentException("Compressed DXT data is too short.");

        byte[] output = new byte[checked(width * height * 4)];

        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        for (int by = 0; by < height; by += 4)
        {
            for (int bx = 0; bx < width; bx += 4)
            {
                DecodeBlock(reader, output, width, height, bx, by);
            }
        }
        return output;
    }

    private void DecodeBlock(BinaryReader reader, byte[] final, int width, int height, int px, int py)
    {
        ulong alphaBits = reader.ReadUInt64();
        byte[] alpha = DecodeExplicitAlpha(alphaBits);
        ColorRgba32[,] colors = DecodeFourColors(reader);

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                int dstX = px + x;
                int dstY = py + y;

                if (dstX >= width || dstY >= height) continue;

                int index = (dstY * width + dstX) * 4;
                int pixelIndex = y * 4 + x;

                ColorRgba32 color = colors[x, y];

                final[index + 0] = color.r;
                final[index + 1] = color.g;
                final[index + 2] = color.b;
                final[index + 3] = alpha[pixelIndex];
            }
        }
    }

}