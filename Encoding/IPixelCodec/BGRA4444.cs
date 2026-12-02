namespace ChihiroImage;

public sealed class BGRA4444Codec : IPixelCodec
{
    public int BytesPerPixel => 2;
    public EndianType Endian;

    public BGRA4444Codec(EndianType endian)
    {
        Endian = endian;
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        ushort v;

        if (Endian == EndianType.BigEndian)
            v = (ushort)((src[s] << 8) | src[s + 1]);
        else
            v = (ushort)(src[s] | (src[s + 1] << 8));

        int b = (v >> 12) & 0x0F;
        int g = (v >> 8) & 0x0F;
        int r = (v >> 4) & 0x0F;
        int a = v & 0x0F;

        dst[d + 0] = (byte)(r * 17); // R
        dst[d + 1] = (byte)(g * 17); // G
        dst[d + 2] = (byte)(b * 17); // B
        dst[d + 3] = (byte)(a * 17); // A
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        int r = (src[s + 0] * 15 + 127) / 255;
        int g = (src[s + 1] * 15 + 127) / 255;
        int b = (src[s + 2] * 15 + 127) / 255;
        int a = (src[s + 3] * 15 + 127) / 255;

        ushort v = (ushort)((b << 12) | (g << 8) | (r << 4) | a);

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
