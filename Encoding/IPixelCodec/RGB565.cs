namespace ChihiroImage;

public sealed class RGB565Codec : IPixelCodec
{
    public int BytesPerPixel => 2;
    public EndianType Endian;

    public RGB565Codec(EndianType endian)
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

        int r = (v >> 11) & 0x1F;
        int g = (v >> 5) & 0x3F;
        int b = v & 0x1F;

        dst[d + 0] = (byte)((r << 3) | (r >> 2)); // R
        dst[d + 1] = (byte)((g << 2) | (g >> 4)); // G
        dst[d + 2] = (byte)((b << 3) | (b >> 2)); // B
        dst[d + 3] = 255;                       // A
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        int r = src[s + 0] >> 3;
        int g = src[s + 1] >> 2;
        int b = src[s + 2] >> 3;

        ushort v = (ushort)((r << 11) | (g << 5) | b);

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
