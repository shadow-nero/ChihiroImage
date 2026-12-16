namespace ChihiroImage.Core.Interfaces;

public interface IDirectFormat : ITextureFormat
{
    int BitsPerPixel { get; }
    byte[] Decode(byte[] data, int width, int height);
    byte[] Encode(byte[] rgbaData, int width, int height);
}

public sealed class DirectFormat : IDirectFormat
{
    public string Name { get; }
    public int BitsPerPixel => codec.BytesPerPixel * 8;
    public int BytePerPixel => codec.BytesPerPixel;
    public PixelFormatType Format { get; }

    private readonly IPixelCodec codec;

    public DirectFormat(string name, PixelFormatType format, IPixelCodec codec)
    {
        Name = name;
        Format = format;
        this.codec = codec;
    }

    public byte[] Decode(byte[] data, int width, int height)
    {
        byte[] rgba = new byte[width * height * 4];

        int src = 0;
        int dst = 0;

        int pixels = width * height;

        for (int i = 0; i < pixels; i++)
        {
            codec.DecodePixel(data, src, rgba, dst);
            src += codec.BytesPerPixel;
            dst += 4;
        }

        return rgba;
    }

    public byte[] Encode(byte[] rgba, int width, int height)
    {
        byte[] dst = new byte[width * height * codec.BytesPerPixel];

        int src = 0;
        int outp = 0;
        int pixels = width * height;

        for (int i = 0; i < pixels; i++)
        {
            codec.EncodePixel(rgba, src, dst, outp);
            src += 4;
            outp += codec.BytesPerPixel;
        }

        return dst;
    }
}