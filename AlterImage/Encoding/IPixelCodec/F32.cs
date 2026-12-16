using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class F32Codec : IPixelCodec
{
    public int BytesPerPixel => 4;
    public EndianType Endian;

    public F32Codec(EndianType endian)
    {
        Endian = endian;
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        uint bits;

        if (Endian == EndianType.BigEndian)
        {
            bits =
                ((uint)src[s + 0] << 24) |
                ((uint)src[s + 1] << 16) |
                ((uint)src[s + 2] << 8) |
                src[s + 3];
        }
        else
        {
            bits =
                (uint)src[s + 0] |
                ((uint)src[s + 1] << 8) |
                ((uint)src[s + 2] << 16) |
                ((uint)src[s + 3] << 24);
        }

        float value = BitConverter.Int32BitsToSingle((int)bits);

        if (float.IsNaN(value))
            value = 0f;

        value = Math.Clamp(value, 0f, 1f);

        byte gray = (byte)MathF.Round(value * 255f);

        dst[d + 0] = gray; // R
        dst[d + 1] = gray; // G
        dst[d + 2] = gray; // B
        dst[d + 3] = 255;  // A
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        int r = src[s + 0];
        int g = src[s + 1];
        int b = src[s + 2];

        int gray = (77 * r + 150 * g + 29 * b + 128) >> 8;
        float value = gray / 255f;

        uint bits = (uint)BitConverter.SingleToInt32Bits(value);

        if (Endian == EndianType.BigEndian)
        {
            dst[d + 0] = (byte)(bits >> 24);
            dst[d + 1] = (byte)(bits >> 16);
            dst[d + 2] = (byte)(bits >> 8);
            dst[d + 3] = (byte)bits;
        }
        else
        {
            dst[d + 0] = (byte)bits;
            dst[d + 1] = (byte)(bits >> 8);
            dst[d + 2] = (byte)(bits >> 16);
            dst[d + 3] = (byte)(bits >> 24);
        }
    }
}
