using ChihiroImage.ChihiroImage.Encoding.Compression.CompressionHelpers;
using static ChihiroImage.Encoding.Compression.CompressionHelpers.DxtColorHelper;

namespace ChihiroImage;

public class DXT1Compression : ICompression
{

    public string Name => "DXT1";
    public int BlockWidth => 4;
    public int BlockHeight => 4;
    public int BytesPerBlock => 8;
    public int BitsPerPixel => 4;
    public int BytePerPixel => 8;
    public PixelFormatType Format => PixelFormatType.DXT1;

    private readonly bool Opaque;
    private readonly uint _Color3;

    public DXT1Compression(PixelFormatType mode)
    {
        Opaque = mode == PixelFormatType.DXT1Opaque;
        _Color3 = mode == PixelFormatType.DXT1Opaque ? 0xFF000000 : 0;
    }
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
                if (Opaque) ForceOpaque(block);

                byte[] compressed =
                    quality switch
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
        var (colorA, colorB) = SelectEndpoints(block);
        return EncodeBlock(colorA, colorB, block);
    }

    private byte[] EncodeBlock(ColorRgba32 colorA, ColorRgba32 colorB, ColorRgba32[,] block)
    {

        ushort c0 = RGB565(colorA.r, colorA.g, colorA.b);
        ushort c1 = RGB565(colorB.r, colorB.g, colorB.b);

        if (c0 <= c1 && true)
        {
            ushort tmp = c0; c0 = c1; c1 = tmp;
        }

        ColorRgba32 p0 = From565(c0);
        ColorRgba32 p1 = From565(c1);

        ColorRgba32[] palette = new ColorRgba32[4];
        palette[0] = p0;
        palette[1] = p1;

        if (c0 > c1 || Opaque)
        {
            palette[2] = Interpolate(p0, p1, 1f / 3f);
            palette[3] = Interpolate(p0, p1, 2f / 3f);
        }
        else
        {
            palette[2] = Interpolate(p0, p1, 0.5f);
            palette[3] = new ColorRgba32(0, 0, 0, 0); // transparent
        }

        uint indices = 0;
        int bitPos = 0;
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                var px = block[x, y];
                int best = 0;
                double bestDist = double.MaxValue;
                for (int i = 0; i < 4; i++)
                {
                    double dist = ColorDistance(px, palette[i]);
                    if (dist < bestDist) { best = i; bestDist = dist; }
                }
                indices |= (uint)(best << bitPos);
                bitPos += 2;
            }
        }

        byte[] outBytes = new byte[8];
        BitConverter.GetBytes((ushort)c0).CopyTo(outBytes, 0);
        BitConverter.GetBytes((ushort)c1).CopyTo(outBytes, 2);
        BitConverter.GetBytes(indices).CopyTo(outBytes, 4);
        return outBytes;
    }

    private static void ForceOpaque(ColorRgba32[,] blk)
    {
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                blk[x, y].a = 255;
    }

    public byte[] Decode(byte[] data, int width, int height)
    {
        var output = new byte[width * height * 4];
        using var ms = new MemoryStream(data);
        using var reader = new BinaryReader(ms);

        int stride = width * 4;

        for (int by = 0; by < height; by += 4)
        {
            for (int bx = 0; bx < width; bx += 4)
            {
                DecodeBlock(reader, output, stride, bx, by);
            }
        }

        return output;
    }

    private void DecodeBlock(BinaryReader reader, byte[] final, int stride, int px, int py)
    {
        uint color0 = reader.ReadUInt16();
        uint color1 = reader.ReadUInt16();
        uint indexBlock = reader.ReadUInt32();

        uint color2, color3;

        var r0 = (color0 >> 11) & 0x1F;
        var g0 = (color0 >> 5) & 0x3F;
        var b0 = color0 & 0x1F;

        var r1 = (color1 >> 11) & 0x1F;
        var g1 = (color1 >> 5) & 0x3F;
        var b1 = color1 & 0x1F;

        color0 = RGB(Scale031(r0), Scale063(g0), Scale031(b0));
        color1 = RGB(Scale031(r1), Scale063(g1), Scale031(b1));

        if (color0 > color1 || Opaque)
        {
            color2 = RGB(Scale093(2 * r0 + r1), Scale189(2 * g0 + g1), Scale093(2 * b0 + b1));
            color3 = RGB(Scale093(r0 + 2 * r1), Scale189(g0 + 2 * g1), Scale093(b0 + 2 * b1));
        }
        else
        {
            color2 = RGB(Scale062(r0 + r1), Scale126(g0 + g1), Scale062(b0 + b1));
            color3 = _Color3;
        }

        uint[] colors = { color0, color1, color2, color3 };

        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                int shift = 2 * (4 * y + x);
                uint index = (indexBlock >> shift) & 0x03;
                uint color = colors[index];

                int dstX = px + x;
                int dstY = py + y;
                int dstIndex = (dstY * stride) + dstX * 4;

                if (dstIndex + 3 < final.Length)
                {
                    final[dstIndex + 0] = (byte)(color & 0xFF);         // R
                    final[dstIndex + 1] = (byte)((color >> 8) & 0xFF);  // G
                    final[dstIndex + 2] = (byte)((color >> 16) & 0xFF); // B
                    final[dstIndex + 3] = (byte)((color >> 24) & 0xFF); // A

                }
            }
        }
    }
}