using ChihiroImage.Core.Interfaces;
using ChihiroImage.Encoding.Compression.Helpers;
using static ChihiroImage.Encoding.Compression.Helpers.DxtColorHelper;

namespace ChihiroImage.Encoding.Compression;

public class DXT4Compression : ICompression
{
    public string Name => "DXT4";
    public int BlockWidth => 4;
    public int BlockHeight => 4;
    public int BytesPerBlock => 16;
    public int BitsPerPixel => 8;
    public int BytePerPixel => 8;
    public PixelFormatType Format => PixelFormatType.DXT4;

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
        byte[] alphaBlock = new byte[8];
        EncodeInterpolatedAlpha(block, alphaBlock);
        byte[] alpha = DecodeInterpolatedAlpha(alphaBlock);
        ColorRgba32[,] premultiplied = PremultiplyRGB(block, alpha);
        var (colorA, colorB) = SelectEndpoints(premultiplied);
        return EncodeBlock(colorA, colorB, premultiplied, alphaBlock, quality);
    }
    private byte[] EncodeBlock(ColorRgba32 colorA, ColorRgba32 colorB, ColorRgba32[,] block, byte[] alphaBlock, CompressionQuality quality)
    {
        byte[] output = new byte[16];
        Buffer.BlockCopy(alphaBlock, 0, output, 0, 8);
        EncodeFourColors(colorA, colorB, block, output, 8, quality);
        return output;
    }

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
        byte[] alphaBlock = reader.ReadBytes(8);
        if (alphaBlock.Length != 8) throw new EndOfStreamException("Incomplete DXT4 alpha block.");

        byte[] alpha = DecodeInterpolatedAlpha(alphaBlock);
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
                byte a = alpha[pixelIndex];

                final[index + 0] = Unpremultiply(color.r, a);
                final[index + 1] = Unpremultiply(color.g, a);
                final[index + 2] = Unpremultiply(color.b, a);
                final[index + 3] = a;
            }
        }
    }
}