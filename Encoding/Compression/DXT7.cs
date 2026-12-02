// BC7 encoding implementation.
//
// Based in part on BCnEncoder.NET by Nomi Lakkala.
// Original project: https://github.com/Nominom/BCnEncoder.NET
//
// Original code licensed under the MIT License.
// See THIRD_PARTY_NOTICES.md for copyright and license details.
//
// Modified and integrated into ChihiroImage.

using ChihiroImage.Stream;
using ChihiroImage.Compression.AuxiliaryFunction;

namespace ChihiroImage;

public class DXT7Compression : ICompression
{
    public string Name => "BC7/BPTC";
    public int BlockWidth => 4;
    public int BlockHeight => 4;
    public int BytesPerBlock => 16;
    public int BitsPerPixel => 8;
    public int BytePerPixel => 8;

    public PixelFormatType Format => PixelFormatType.DXT7;

    public byte[] Encode(byte[] data, int width, int height, CompressionQuality quality)
    {
        int level = quality switch
        {
            CompressionQuality.Fast => 0,
            CompressionQuality.Balanced => 1,
            CompressionQuality.BestQuality => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(quality))
        };

        return BC7Encoder.Encode(data, width, height, level);
    }

    public byte[] Decode(byte[] data, int width, int height)
    {
        int blockWidthCount = (width + 3) / 4;
        int blockHeightCount = (height + 3) / 4;

        int stride = width * 4;
        var output = new byte[height * stride];

        int dataOffset = 0;

        for (int by = 0; by < blockHeightCount; by++)
        {
            for (int bx = 0; bx < blockWidthCount; bx++)
            {

                var block = new byte[BytesPerBlock];
                Array.Copy(data, dataOffset, block, 0, BytesPerBlock);
                dataOffset += BytesPerBlock;

                var decodedBlock = DecodeBlock(block);

                for (int y = 0; y < BlockHeight; y++)
                {
                    int pixelY = by * BlockHeight + y;
                    if (pixelY >= height) continue;

                    for (int x = 0; x < BlockWidth; x++)
                    {
                        int pixelX = bx * BlockWidth + x;
                        if (pixelX >= width) continue;

                        int srcIndex = (y * BlockWidth + x) * 4;
                        int dstIndex = (pixelY * stride) + (pixelX * 4);

                        output[dstIndex + 0] = decodedBlock[srcIndex + 0]; // R
                        output[dstIndex + 1] = decodedBlock[srcIndex + 1]; // G
                        output[dstIndex + 2] = decodedBlock[srcIndex + 2]; // B
                        output[dstIndex + 3] = decodedBlock[srcIndex + 3]; // A
                    }
                }
            }
        }

        return output;
    }

    static readonly Mode[] Modes =
    {
        new Mode(3, 4, false, false, 4, 0, true,  false, 3, 0),
        new Mode(2, 6, false, false, 6, 0, false, true,  3, 0),
        new Mode(3, 6, false, false, 5, 0, false, false, 2, 0),
        new Mode(2, 6, false, false, 7, 0, true,  false, 2, 0),
        new Mode(1, 0, true,  true,  5, 6, false, false, 2, 3),
        new Mode(1, 0, true,  false, 7, 8, false, false, 2, 2),
        new Mode(1, 0, false, false, 7, 7, true,  false, 4, 0),
        new Mode(2, 6, false, false, 5, 5, true,  false, 2, 0)
    };

    public byte[] DecodeBlock(byte[] Block4x4)
    {
        var stride = BlockWidth * 4;
        var output = new byte[BlockHeight * stride];

        int modeIndex = TrailingZeroCount(Block4x4[0]);
        if (modeIndex >= Modes.Length)
        {

        }
        if (modeIndex >= Modes.Length)
        {

            for (int i = 0; i < output.Length; i += 4)
            {
                output[i + 0] = 0;   // R
                output[i + 1] = 0;   // G
                output[i + 2] = 0;   // B
                output[i + 3] = 255; // A (opaco)
            }

            return output;
        }
        var mode = Modes[modeIndex];

        var bits = BitReader.From(Block4x4);

        bits.Get(modeIndex + 1);

        var partition = mode.Pb != 0 ? bits.Get(mode.Pb) : 0;
        var rotation = mode.Rb ? bits.Get(2) : 0;
        var selection = mode.Isb && bits.Get(1) != 0;

        var numColors = mode.Ns * 2;
        Span<int> colors = stackalloc int[numColors * 4];

        // read colors !!!
        for (var c = 0; c < 3; c++)
        {
            for (var i = 0; i < numColors; i++)
            {
                colors[i * 4 + c] = bits.Get(mode.Cb);
            }
        }
        // Read Alpha
        if (mode.Ab != 0)
        {
            for (var i = 0; i < numColors; i++)
            {
                colors[i * 4 + 3] = bits.Get(mode.Ab);
            }
        }
        // Read endpoint p-bit, looks interesting
        if (mode.Epb)
        {
            for (var i = 0; i < numColors; i++)
            {
                var pBit = bits.Get1();
                for (var c = 0; c < 4; c++)
                {
                    colors[i * 4 + c] = (colors[i * 4 + c] << 1) | pBit;
                }
            }
        }
        if (mode.Spb)
        {
            var sBit1 = bits.Get1();
            var sBit2 = bits.Get1();
            for (var c = 0; c < 4; c++)
            {
                colors[0 * 4 + c] = (colors[0 * 4 + c] << 1) | sBit1;
                colors[1 * 4 + c] = (colors[1 * 4 + c] << 1) | sBit1;
                colors[2 * 4 + c] = (colors[2 * 4 + c] << 1) | sBit2;
                colors[3 * 4 + c] = (colors[3 * 4 + c] << 1) | sBit2;
            }
        }
        // Unpack Colors
        var extraBits = (mode.Epb ? 1 : 0) + (mode.Spb ? 1 : 0);
        var colorBits = mode.Cb + extraBits;
        var alphaBits = mode.Ab + extraBits;

        for (var i = 0; i < numColors; i++)
        {
            if (colorBits < 8)
            {
                colors[i * 4 + 0] = Unpack(colors[i * 4 + 0], colorBits);
                colors[i * 4 + 1] = Unpack(colors[i * 4 + 1], colorBits);
                colors[i * 4 + 2] = Unpack(colors[i * 4 + 2], colorBits);
            }

            if (mode.Ab != 0 && alphaBits < 8)
            {
                colors[i * 4 + 3] = Unpack(colors[i * 4 + 3], alphaBits);
            }
        }

        // Opaque mode, It's too perfect lol
        if (mode.Ab == 0)
        {
            for (var i = 0; i < numColors; i++)
            {
                colors[i * 4 + 3] = 0xFF;
            }
        }

        var partitions = AuxiliaryFunctions.Partition(mode.Ns, partition);
        var indexBits1 = AuxiliaryFunctions.IndexBits(ref bits, mode.Ib1, mode.Ns, partition);
        var indexBits2 = AuxiliaryFunctions.IndexBits(ref bits, mode.Ib2, mode.Ns, partition);
        var weights1 = AuxiliaryFunctions.Weights(mode.Ib1);
        var weights2 = AuxiliaryFunctions.Weights(mode.Ib2);
        var mask1 = (1 << mode.Ib1) - 1;
        var mask2 = (1 << mode.Ib2) - 1;

        for (var y = 0; y < BlockHeight; y++)
        {
            var dstPos = y * stride;
            for (var x = 0; x < BlockWidth; x++)
            {
                int weight1 = weights1[(int)(indexBits1 & mask1)];
                var cWeight = weight1;
                var aWeight = weight1;
                indexBits1 >>= mode.Ib1;

                if (mode.Ib2 != 0)
                {
                    int weight2 = weights2[(int)(indexBits2 & mask2)];
                    if (selection)
                        cWeight = weight2;
                    else
                        aWeight = weight2;

                    indexBits2 >>= mode.Ib2;
                }

                var pIndex = (int)(partitions & 3);
                var baseIndex = pIndex * 8;
                var r = AuxiliaryFunctions.Interpolate(colors[baseIndex + 0], colors[baseIndex + 4], cWeight);
                var g = AuxiliaryFunctions.Interpolate(colors[baseIndex + 1], colors[baseIndex + 5], cWeight);
                var b = AuxiliaryFunctions.Interpolate(colors[baseIndex + 2], colors[baseIndex + 6], cWeight);
                var a = AuxiliaryFunctions.Interpolate(colors[baseIndex + 3], colors[baseIndex + 7], aWeight);
                partitions >>= 2;

                if (rotation != 0)
                {
                    switch (rotation)
                    {
                        case 1:
                            (a, r) = (r, a);
                            break;
                        case 2:
                            (a, g) = (g, a);
                            break;
                        case 3:
                            (a, b) = (b, a);
                            break;
                    }
                }

                var index = dstPos + x * 4;
                var color = r | (g << 8) | (b << 16) | (a << 24);

                output[index + 0] = (byte)(color & 0xFF);
                output[index + 1] = (byte)((color >> 8) & 0xFF);
                output[index + 2] = (byte)((color >> 16) & 0xFF);
                output[index + 3] = (byte)((color >> 24) & 0xFF);

            }
        }

        return output;

    }
    public static int TrailingZeroCount(byte value)
    {
        if (value == 0)
            return 8;

        int count = 0;
        while ((value & 1) == 0)
        {
            count++;
            value >>= 1;
        }
        return count;
    }
    static int Unpack(int i, int n)
    {
        return i << (8 - n) | i >> (2 * n - 8);
    }
    public struct Mode
    {
        public byte Ns;
        public byte Pb;
        public bool Rb;
        public bool Isb;
        public byte Cb;
        public byte Ab;
        public bool Epb;
        public bool Spb;
        public byte Ib1;
        public byte Ib2;

        public Mode(byte ns, byte pb, bool rb, bool isb, byte cb, byte ab, bool epb, bool spb, byte ib1, byte ib2)
        {
            Ns = ns;
            Pb = pb;
            Rb = rb;
            Isb = isb;
            Cb = cb;
            Ab = ab;
            Epb = epb;
            Spb = spb;
            Ib1 = ib1;
            Ib2 = ib2;
        }
    }
}


