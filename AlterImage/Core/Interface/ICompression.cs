namespace ChihiroImage.Core.Interfaces;

public interface ICompression : ITextureFormat
{
    int BlockWidth { get; }
    int BlockHeight { get; }
    int BytesPerBlock { get; }
    int BitsPerPixel { get; }
    byte[] Decode(byte[] data, int width, int height);
    byte[] Encode(byte[] rgbaData, int width, int height, CompressionQuality quality);
}