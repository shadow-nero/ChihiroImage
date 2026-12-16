namespace ChihiroImage.Core.Interfaces;

public interface ISwizzle
{
    string Name { get; }
    byte[] Swizzle(byte[] input, int width, int height, ITextureFormat format);
    byte[] Unswizzle(byte[] input, int width, int height, ITextureFormat format);
}