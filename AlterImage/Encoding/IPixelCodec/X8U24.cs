using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class X8U24Codec : IPixelCodec
{
    public int BytesPerPixel => 4;
    public EndianType Endian;

    public X8U24Codec(EndianType endian)
    {
        Endian = endian;
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        uint v;

        if (Endian == EndianType.BigEndian)
        {
            v = ((uint)src[s + 0] << 24) | ((uint)src[s + 1] << 16) | ((uint)src[s + 2] << 8) | src[s + 3];
        }
        else
        {
            v = (uint)src[s + 0] | ((uint)src[s + 1] << 8) | ((uint)src[s + 2] << 16) | ((uint)src[s + 3] << 24);
        }

        uint value = v & 0x00FFFFFF;

        dst[d + 0] = (byte)(value >> 16); // R
        dst[d + 1] = (byte)(value >> 8);  // G
        dst[d + 2] = (byte)value;         // B
        dst[d + 3] = 255;                 // A
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        uint value = ((uint)src[s + 0] << 16) | ((uint)src[s + 1] << 8) | src[s + 2];
        uint v = value & 0x00FFFFFF;

        if (Endian == EndianType.BigEndian)
        {
            dst[d + 0] = (byte)(v >> 24);
            dst[d + 1] = (byte)(v >> 16);
            dst[d + 2] = (byte)(v >> 8);
            dst[d + 3] = (byte)v;
        }
        else
        {
            dst[d + 0] = (byte)v;
            dst[d + 1] = (byte)(v >> 8);
            dst[d + 2] = (byte)(v >> 16);
            dst[d + 3] = (byte)(v >> 24);
        }
    }
}
