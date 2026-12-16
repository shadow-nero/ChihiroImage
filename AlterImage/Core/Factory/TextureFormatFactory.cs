using ChihiroImage.Core.Interfaces;
using ChihiroImage.Encoding.Compression;
using ChihiroImage.Encoding.Indexed;

namespace ChihiroImage.Core.Factories;

public static class TextureFormatFactory
{
    public static ITextureFormat Create(PixelFormatType format, EndianType endian)
    {
        return format switch
        {
            PixelFormatType.RGBA8888 or
            PixelFormatType.ARGB8888 or
            PixelFormatType.ABGR8888 or
            PixelFormatType.BGRA8888 or
            PixelFormatType.XRGB8888 or
            PixelFormatType.XBGR8888 or
            PixelFormatType.RGBX8888 or
            PixelFormatType.BGRX8888 or
            PixelFormatType.RABG8888 or
            PixelFormatType.RAGB8888 or
            PixelFormatType.BARG8888 or
            PixelFormatType.BAGR8888 or
            PixelFormatType.RGB888 or
            PixelFormatType.BGR888 or
            PixelFormatType.RGB565 or
            PixelFormatType.BGR565 or
            PixelFormatType.ARGB1555 or
            PixelFormatType.ABGR1555 or
            PixelFormatType.RGBA5551 or
            PixelFormatType.BGRA5551 or
            PixelFormatType.XRGB1555 or
            PixelFormatType.XBGR1555 or
            PixelFormatType.RGBX5551 or
            PixelFormatType.BGRX5551 or
            PixelFormatType.ARGB4444 or
            PixelFormatType.ABGR4444 or
            PixelFormatType.RGBA4444 or
            PixelFormatType.BGRA4444 or
            PixelFormatType.XRGB4444 or
            PixelFormatType.XBGR4444 or
            PixelFormatType.RGBX4444 or
            PixelFormatType.BGRX4444 or
            PixelFormatType.X8U24 or
            PixelFormatType.U8 or
            PixelFormatType.U16 or
            PixelFormatType.F16 or
            PixelFormatType.F32 or
            PixelFormatType.F16x4 => CreateDirect(format, PixelCodecFactory.Create(format, endian)),

            // Indexed
            PixelFormatType.Indexed4 => CreateIndexed(4),
            PixelFormatType.Indexed8 => CreateIndexed(8),

            // Compression

            PixelFormatType.DXT1 => new DXT1Compression(PixelFormatType.DXT1),
            PixelFormatType.DXT2 => new DXT2Compression(),
            PixelFormatType.DXT1Opaque => new DXT1Compression(PixelFormatType.DXT1Opaque),
            PixelFormatType.DXT3 => new DXT3Compression(),
            PixelFormatType.DXT4 => new DXT4Compression(),
            PixelFormatType.DXT5 => new DXT5Compression(),
            PixelFormatType.DXT7 => new DXT7Compression(),
            PixelFormatType.ATI2 => new BC5Compression(),
            _ => throw new NotSupportedException($"The {format} format is not supported.")
        };
    }

    private static IDirectFormat CreateDirect(PixelFormatType format, IPixelCodec codec)
    {
        return new DirectFormat(format.ToString(), format, codec);
    }
    private static IIndexedFormat CreateIndexed(int indexBits)
    {
        if (indexBits <= 0) throw new ArgumentException("Indexed requires colorCount > 0");
        return new Indexed(indexBits);
    }
}