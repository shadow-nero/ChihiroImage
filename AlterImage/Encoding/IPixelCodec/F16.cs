using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class F16Codec : IPixelCodec
{
    public int BytesPerPixel => 2;
    public EndianType Endian;

    public F16Codec(EndianType endian)
    {
        Endian = endian;
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        ushort bits;

        if (Endian == EndianType.BigEndian)
            bits = (ushort)((src[s] << 8) | src[s + 1]);
        else
            bits = (ushort)(src[s] | (src[s + 1] << 8));

        Half half = BitConverter.UInt16BitsToHalf(bits);
        float value = (float)half;

        if (float.IsNaN(value)) value = 0;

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

        float gray = (77 * r + 150 * g + 29 * b) / (255f * 256f);

        Half half = (Half)gray;
        ushort bits = BitConverter.HalfToUInt16Bits(half);

        if (Endian == EndianType.BigEndian)
        {
            dst[d + 0] = (byte)(bits >> 8);
            dst[d + 1] = (byte)bits;
        }
        else
        {
            dst[d + 0] = (byte)bits;
            dst[d + 1] = (byte)(bits >> 8);
        }
    }
}
