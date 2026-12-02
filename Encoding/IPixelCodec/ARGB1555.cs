namespace ChihiroImage;

public sealed class ARGB1555Codec : IPixelCodec
{
    public int BytesPerPixel => 2;
    public EndianType Endian;

    public ARGB1555Codec(EndianType endian)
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

        int a = (v >> 15) & 0x01;
        int r = (v >> 10) & 0x1F;
        int g = (v >> 5) & 0x1F;
        int b = v & 0x1F;

        dst[d + 0] = (byte)((r << 3) | (r >> 2)); // R
        dst[d + 1] = (byte)((g << 3) | (g >> 2)); // G
        dst[d + 2] = (byte)((b << 3) | (b >> 2)); // B
        dst[d + 3] = (byte)(a != 0 ? 255 : 0);   // A
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        int r = (src[s + 0] * 31 + 127) / 255;
        int g = (src[s + 1] * 31 + 127) / 255;
        int b = (src[s + 2] * 31 + 127) / 255;
        int a = src[s + 3] >= 128 ? 1 : 0;

        ushort v = (ushort)((a << 15) | (r << 10) | (g << 5) | b);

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
