using ChihiroImage.Core.Interfaces;
using ChihiroImage.Encoding.Compression.Helpers;
using static ChihiroImage.Encoding.Compression.Helpers.DxtColorHelper;

namespace ChihiroImage.Encoding.Compression;

public sealed class BC5Compression : ICompression
{
    public string Name => "ATI2";
    public PixelFormatType Format => PixelFormatType.ATI2;
    public int BlockWidth => 4;
    public int BlockHeight => 4;
    public int BytesPerBlock => 16;
    public int BitsPerPixel => 8;
    public int BytePerPixel => 8;

    public byte[] Encode(byte[] data, int width, int height, CompressionQuality quality)
    {

        if (data.Length != checked(width * height * 4)) throw new ArgumentException("Input must contain width * height * 4 RGBA bytes.", nameof(data));

        int blocksX = (width + 3) / 4;
        int blocksY = (height + 3) / 4;
        byte[] output = new byte[checked(blocksX * blocksY * BytesPerBlock)];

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
        byte[] red = new byte[16];
        byte[] green = new byte[16];

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                int index = y * 4 + x;

                red[index] = block[x, y].r;
                green[index] = block[x, y].g;
            }
        }
        return EncodeBlock(red, green, quality);
    }

    private byte[] EncodeBlock(byte[] red, byte[] green, CompressionQuality quality)
    {
        byte[] output = new byte[16];
        EncodeBC4(red, output, 0, quality);
        EncodeBC4(green, output, 8, quality);
        return output;
    }

    public byte[] Decode(byte[] data, int width, int height)
    {
        int blocksX = (width + 3) / 4;
        int blocksY = (height + 3) / 4;
        int expected = checked(blocksX * blocksY * BytesPerBlock);

        if (data.Length != expected) throw new ArgumentException($"Invalid BC5 data size: expected {expected} bytes.", nameof(data));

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
        byte[] block = reader.ReadBytes(16);

        if (block.Length != 16) throw new EndOfStreamException("Incomplete BC5 block.");

        byte[] red = DecodeInterpolatedAlpha(block, 0);
        byte[] green = DecodeInterpolatedAlpha(block, 8);

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                int dstX = px + x;
                int dstY = py + y;

                if (dstX >= width || dstY >= height)
                    continue;

                int pixel = y * 4 + x;
                int dstIndex = (dstY * width + dstX) * 4;

                final[dstIndex + 0] = red[pixel];
                final[dstIndex + 1] = green[pixel];
                final[dstIndex + 2] = 0;
                final[dstIndex + 3] = 255;
            }
        }
    }
}
