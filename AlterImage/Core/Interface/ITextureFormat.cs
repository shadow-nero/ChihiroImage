namespace ChihiroImage.Core.Interfaces;

public interface ITextureFormat
{
    string Name { get; }
    PixelFormatType Format { get; }
    int BitsPerPixel { get; }
    int BytePerPixel { get; }
}
