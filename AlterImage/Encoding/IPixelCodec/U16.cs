using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class U16Codec : IPixelCodec
{
    public int BytesPerPixel => 2;
    public EndianType Endian;

    public U16Codec(EndianType endian)
    {
        Endian = endian;
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        ushort v;

        if (Endian == EndianType.BigEndian)
        {
            v = (ushort)((src[s] << 8) | src[s + 1]);
        }
        else
        {
            v = (ushort)(src[s] | (src[s + 1] << 8));
        }

        byte value = (byte)(((uint)v * 255 + 32767) / 65535);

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
        ushort v = (ushort)(gray * 257);

        if (Endian == EndianType.BigEndian)
        {
            dst[d + 0] = (byte)(v >> 8);
            dst[d + 1] = (byte)(v & 0xFF);
        }
        else
        {
            dst[d + 0] = (byte)(v & 0xFF);
            dst[d + 1] = (byte)(v >> 8);
        }
    }
}
