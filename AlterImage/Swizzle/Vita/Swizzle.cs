using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Swizzling;

public class VitaSwizzle : ISwizzle
{
    public string Name => "Vita Swizzle";

    public byte[] Swizzle(byte[] input, int width, int height, ITextureFormat format)
    {
        return Transform(input, width, height, format, true);
    }

    public byte[] Unswizzle(byte[] input, int width, int height, ITextureFormat format)
    {
        return Transform(input, width, height, format, false);
    }
    private static byte[] Transform(byte[] input, int width, int height, ITextureFormat format, bool swizzle)
    {
        if (input == null) throw new ArgumentNullException(nameof(input));
        if (format == null) throw new ArgumentNullException(nameof(format));
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        int unitWidth;
        int unitHeight;
        int unitSize;

        if (format is ICompression compressed)
        {
            if (compressed.BlockWidth <= 0 || compressed.BlockHeight <= 0 || compressed.BytesPerBlock <= 0)
            {
                throw new InvalidOperationException("Invalid ICompression block dimensions/byte count.");
            }

            unitWidth = DivideRoundUp(width, compressed.BlockWidth);
            unitHeight = DivideRoundUp(height, compressed.BlockHeight);
            unitSize = compressed.BytesPerBlock;
        }
        else
        {
            unitWidth = width;
            unitHeight = height;
            unitSize = format.BytePerPixel;

            if (unitSize <= 0)
            {
                throw new NotSupportedException( "This format is not stored as whole bytes per pixel. " + "Packed indexed formats (e.g. 4bpp) require separate handling.");
            }
        }

        return SwizzleData(input, PowerOfTwo(unitWidth), PowerOfTwo(unitHeight), unitSize, swizzle);
    }
    public static byte[] SwizzleData(byte[] data, int width, int height, int bytesPerPixel, bool swizzle)
    {
        var unswizzled = new byte[data.Length];

        int min = Math.Min(width, height);
        int k = (int)Math.Log(min, 2);

        for (int i = 0; i < width * height; i++)
        {
            int j;
            int x, y;

            if (height < width)
            {
                j = (i >> (2 * k)) << (2 * k)
                    | (DecodeMorton2Y(i) & (min - 1)) << k
                    | (DecodeMorton2X(i) & (min - 1)) << 0;

                x = j / height;
                y = j % height;
            }
            else
            {
                j = (i >> (2 * k)) << (2 * k)
                    | (DecodeMorton2X(i) & (min - 1)) << k
                    | (DecodeMorton2Y(i) & (min - 1)) << 0;

                x = j % width;
                y = j / width;
            }

            int srcIndex = i * bytesPerPixel;
            int dstIndex = ((y * width) + x) * bytesPerPixel;
            if(swizzle)
            {
                
                Array.Copy(data, dstIndex, unswizzled, srcIndex, bytesPerPixel);
            } else
            {
                Array.Copy(data, srcIndex, unswizzled, dstIndex, bytesPerPixel);
            }
                
        }

        return unswizzled;
    }
    public static int Compact1By1(int x)
    {
        x &= 0x55555555;
        x = (x ^ (x >> 1)) & 0x33333333;
        x = (x ^ (x >> 2)) & 0x0f0f0f0f;
        x = (x ^ (x >> 4)) & 0x00ff00ff;
        x = (x ^ (x >> 8)) & 0x0000ffff;
        return x;
    }
    public static int DecodeMorton2X(int code)
    {
        return Compact1By1(code >> 0);
    }

    public static int DecodeMorton2Y(int code)
    {
        return Compact1By1(code >> 1);
    }
    public static int PowerOfTwo(int x)
    {
        if (x < 0)
            return 0;
        --x;
        x |= x >> 1;
        x |= x >> 2;
        x |= x >> 4;
        x |= x >> 8;
        x |= x >> 16;
        return x + 1;
    }
    private static int DivideRoundUp(int value, int divisor)
    {
        return (int)(((long)value + divisor - 1) / divisor);
    }
}
