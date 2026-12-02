namespace ChihiroImage;

public sealed class F16x4Codec : IPixelCodec
{
    public int BytesPerPixel => 8;
    public EndianType Endian;

    public F16x4Codec(EndianType endian)
    {
        Endian = endian;
    }

    private float ReadHalf(byte[] src, int offset)
    {
        ushort bits;

        if (Endian == EndianType.BigEndian)
        {
            bits = (ushort)(
                (src[offset] << 8) |
                src[offset + 1]);
        }
        else
        {
            bits = (ushort)(
                src[offset] |
                (src[offset + 1] << 8));
        }

        return (float)BitConverter.UInt16BitsToHalf(bits);
    }

    private void WriteHalf(byte[] dst, int offset, float value)
    {
        ushort bits = BitConverter.HalfToUInt16Bits((Half)value);

        if (Endian == EndianType.BigEndian)
        {
            dst[offset] = (byte)(bits >> 8);
            dst[offset + 1] = (byte)bits;
        }
        else
        {
            dst[offset] = (byte)bits;
            dst[offset + 1] = (byte)(bits >> 8);
        }
    }

    private static byte ToByte(float value)
    {
        if (float.IsNaN(value))
            return 0;

        value = Math.Clamp(value, 0f, 1f);

        return (byte)MathF.Round(value * 255f);
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        float r, g, b, a;

        if (Endian == EndianType.BigEndian)
        {
            a = ReadHalf(src, s + 0);
            r = ReadHalf(src, s + 2);
            g = ReadHalf(src, s + 4);
            b = ReadHalf(src, s + 6);
        }
        else
        {
            r = ReadHalf(src, s + 0);
            g = ReadHalf(src, s + 2);
            b = ReadHalf(src, s + 4);
            a = ReadHalf(src, s + 6);
        }

        dst[d + 0] = ToByte(r);
        dst[d + 1] = ToByte(g);
        dst[d + 2] = ToByte(b);
        dst[d + 3] = ToByte(a);
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        float r = src[s + 0] / 255f;
        float g = src[s + 1] / 255f;
        float b = src[s + 2] / 255f;
        float a = src[s + 3] / 255f;

        if (Endian == EndianType.BigEndian)
        {
            WriteHalf(dst, d + 0, a);
            WriteHalf(dst, d + 2, r);
            WriteHalf(dst, d + 4, g);
            WriteHalf(dst, d + 6, b);
        }
        else
        {
            WriteHalf(dst, d + 0, r);
            WriteHalf(dst, d + 2, g);
            WriteHalf(dst, d + 4, b);
            WriteHalf(dst, d + 6, a);
        }
    }
}
