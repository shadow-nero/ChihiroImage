namespace ChihiroImage.Core.Interfaces;

public interface IIndexedFormat : ITextureFormat
{
    int BitsPerPixel { get; }
    byte[] Decode(byte[] data, int width, int height, byte[]? palette = null);
    byte[] Encode(byte[] rgbaData, int width, int height, out byte[] palette);
}