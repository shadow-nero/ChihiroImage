namespace ChihiroImage;

public interface ITextureFormat
{
    string Name { get; }
    PixelFormatType Format { get; }
    int BitsPerPixel { get; }
    int BytePerPixel { get; }
}
