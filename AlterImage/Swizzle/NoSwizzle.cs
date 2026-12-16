using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Swizzling;

public class NoSwizzle : ISwizzle
{
    public string Name => "No Swizzle";

    public byte[] Swizzle(byte[] input, int width, int height, ITextureFormat format)
    {
        return input;
    }

    public byte[] Unswizzle(byte[] input, int width, int height, ITextureFormat format)
    {
        return input;
    }
}