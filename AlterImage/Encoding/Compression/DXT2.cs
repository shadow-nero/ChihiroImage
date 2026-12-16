using System.Buffers.Binary;
using ChihiroImage.Core.Interfaces;
using ChihiroImage.Encoding.Compression.Helpers;
using static ChihiroImage.Encoding.Compression.Helpers.DxtColorHelper;

namespace ChihiroImage.Encoding.Compression;

public class DXT2Compression : ICompression
{
    public string Name => "DXT2";
    public int BlockWidth => 4;
    public int BlockHeight => 4;
    public int BytesPerBlock => 16;
    public int BitsPerPixel => 8;
    public int BytePerPixel => 8;
    public PixelFormatType Format => PixelFormatType.DXT2;

    public byte[] Encode(byte[] data, int width, int height, CompressionQuality quality)
    {
        int blocksX = (width + 3) / 4;
        int blocksY = (height + 3) / 4;
        var output = new byte[blocksX * blocksY * BytesPerBlock];

        for (int by = 0; by < height; by += 4)
        {
            for (int bx = 0; bx < width; bx += 4)
            {
                ColorRgba32[,] block = PixelBlock4x4.GetBlockRGBA(data, width, height, bx, by);

                byte[] compressed = quality switch
                {
                    CompressionQuality.Fast => CompressFast(block),
                    _ => CompressFast(block)
                };

                int blockX = bx / 4;
                int blockY = by / 4;
                int outIndex = (blockY * blocksX + blockX) * BytesPerBlock;

                Buffer.BlockCopy(compressed, 0, output, outIndex, BytesPerBlock);
            }
        }
        return output;
    }

    private byte[] CompressFast(ColorRgba32[,] block)
    {
        ColorRgba32[,] premultiplied = PremultiplyRGB(block);
        var (colorA, colorB) = SelectEndpoints(premultiplied);
        return EncodeBlock(colorA, colorB, premultiplied, block);
    }

    private byte[] EncodeBlock(ColorRgba32 colorA, ColorRgba32 colorB, ColorRgba32[,] block, ColorRgba32[,] original)
    {
        byte[] output = new byte[16];
        ulong alphaBits = 0;

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                int a = original[x, y].a;
                ulong a4 = (ulong)((a * 15 + 127) / 255);
                int shift = 4 * (y * 4 + x);
                alphaBits |= a4 << shift;
            }
        }

        BinaryPrimitives.WriteUInt64LittleEndian(output, alphaBits);

        ushort c0 = RGB565(colorA.r, colorA.g, colorA.b);
        ushort c1 = RGB565(colorB.r, colorB.g, colorB.b);

        if (c0 < c1) (c0, c1) = (c1, c0);

        ColorRgba32 p0 = From565(c0);
        ColorRgba32 p1 = From565(c1);
        ColorRgba32[] palette = new ColorRgba32[4];
        palette[0] = p0;
        palette[1] = p1;
        palette[2] = Interpolate(p0, p1, 1f / 3f);
        palette[3] = Interpolate(p0, p1, 2f / 3f);

        uint indices = 0;
        int bitPos = 0;

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                ColorRgba32 px = block[x, y];
                int best = 0;
                double bestDist = double.MaxValue;

                for (int i = 0; i < 4; i++)
                {
                    double dist = ColorDistance(px, palette[i]);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        best = i;
                    }
                }
                indices |= (uint)best << bitPos;
                bitPos += 2;
            }
        }

        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(8), c0);
        BinaryPrimitives.WriteUInt16LittleEndian(output.AsSpan(10), c1);
        BinaryPrimitives.WriteUInt32LittleEndian(output.AsSpan(12), indices);

        return output;
    }

    private static ColorRgba32[,] PremultiplyRGB(ColorRgba32[,] block)
    {
        ColorRgba32[,] result = new ColorRgba32[4, 4];

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                ColorRgba32 px = block[x, y];
                int a4 = (px.a * 15 + 127) / 255;
                int alpha = a4 * 17;

                result[x, y] = new ColorRgba32(
                    (byte)((px.r * alpha + 127) / 255),
                    (byte)((px.g * alpha + 127) / 255),
                    (byte)((px.b * alpha + 127) / 255),
                    px.a);
            }
        }

        return result;
    }

    public byte[] Decode(byte[] data, int width, int height)
    {
        var output = new byte[width * height * 4];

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

    private void DecodeBlock(BinaryReader reader,byte[] final, int width, int height, int px, int py)
    {
        ulong alphaBits = reader.ReadUInt64();
        ushort c0 = reader.ReadUInt16();
        ushort c1 = reader.ReadUInt16();
        uint indexBlock = reader.ReadUInt32();

        ColorRgba32 p0 = From565(c0);
        ColorRgba32 p1 = From565(c1);
        ColorRgba32[] palette = new ColorRgba32[4];
        palette[0] = p0;
        palette[1] = p1;
        palette[2] = Interpolate(p0, p1, 1f / 3f);
        palette[3] = Interpolate(p0, p1, 2f / 3f);

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                int pixelIndex = y * 4 + x;

                int colorIndex = (int)((indexBlock >> (pixelIndex * 2)) & 3);
                int alpha = (int)((alphaBits >> (pixelIndex * 4)) & 15) * 17;

                ColorRgba32 color = palette[colorIndex];
                byte r = 0, g = 0, b = 0;

                if (alpha > 0)
                {
                    r = (byte)Math.Min(255, (color.r * 255 + alpha / 2) / alpha);
                    g = (byte)Math.Min(255, (color.g * 255 + alpha / 2) / alpha);
                    b = (byte)Math.Min(255, (color.b * 255 + alpha / 2) / alpha);
                }

                int dstX = px + x;
                int dstY = py + y;

                if (dstX >= width || dstY >= height)
                    continue;

                int dstIndex = (dstY * width + dstX) * 4;

                final[dstIndex + 0] = r;
                final[dstIndex + 1] = g;
                final[dstIndex + 2] = b;
                final[dstIndex + 3] = (byte)alpha;
            }
        }
    }
}
