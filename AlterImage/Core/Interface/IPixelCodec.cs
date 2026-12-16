namespace ChihiroImage.Core.Interfaces;

public interface IPixelCodec
{
    int BytesPerPixel { get; }
    void DecodePixel(byte[] src, int s, byte[] dst, int d);
    void EncodePixel(byte[] srcRGBA, int s, byte[] dst, int d);
}
