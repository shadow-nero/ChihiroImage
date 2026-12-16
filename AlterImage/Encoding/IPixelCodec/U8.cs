using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class U8Codec : IPixelCodec
{
    public int BytesPerPixel => 1;
    public EndianType Endian;

    public U8Codec(EndianType endian)
    {
        Endian = endian;
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        byte value = src[s];

        dst[d + 0] = value; // R
        dst[d + 1] = value; // G
        dst[d + 2] = value; // B
        dst[d + 3] = 255;   // A
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        int r = src[s + 0];
        int g = src[s + 1];
        int b = src[s + 2];
        int gray = (77 * r + 150 * g + 29 * b + 128) >> 8;

        dst[d] = (byte)gray;
    }
}
