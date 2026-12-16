using ChihiroImage.Core.Interfaces;
using ChihiroImage.Encoding.PixelCodecs;

namespace ChihiroImage.Core.Factories;

public static class PixelCodecFactory
{
    public static IPixelCodec Create(PixelFormatType format, EndianType endian = EndianType.LittleEndian)
    {
        return format switch
        {
            PixelFormatType.RGBA8888 => new Pixel8Codec(endian, 1, PixelChannel.R, PixelChannel.G, PixelChannel.B, PixelChannel.A),
            PixelFormatType.ARGB8888 => new Pixel8Codec(endian, 4, PixelChannel.A, PixelChannel.R, PixelChannel.G, PixelChannel.B),
            PixelFormatType.ABGR8888 => new Pixel8Codec(endian, 1, PixelChannel.A, PixelChannel.B, PixelChannel.G, PixelChannel.R),
            PixelFormatType.BGRA8888 => new Pixel8Codec(endian, 1, PixelChannel.B, PixelChannel.G, PixelChannel.R, PixelChannel.A),
            PixelFormatType.XRGB8888 => new Pixel8Codec(endian, 4, PixelChannel.X, PixelChannel.R, PixelChannel.G, PixelChannel.B),
            PixelFormatType.XBGR8888 => new Pixel8Codec(endian, 4, PixelChannel.X, PixelChannel.B, PixelChannel.G, PixelChannel.R),
            PixelFormatType.RGBX8888 => new Pixel8Codec(endian, 4, PixelChannel.R, PixelChannel.G, PixelChannel.B, PixelChannel.X),
            PixelFormatType.BGRX8888 => new Pixel8Codec(endian, 4, PixelChannel.B, PixelChannel.G, PixelChannel.R, PixelChannel.X),
            PixelFormatType.RABG8888 => new Pixel8Codec(endian, 4, PixelChannel.R, PixelChannel.A, PixelChannel.B, PixelChannel.G),
            PixelFormatType.RAGB8888 => new Pixel8Codec(endian, 4, PixelChannel.R, PixelChannel.A, PixelChannel.G, PixelChannel.B),
            PixelFormatType.BARG8888 => new Pixel8Codec(endian, 4, PixelChannel.B, PixelChannel.A, PixelChannel.R, PixelChannel.G),
            PixelFormatType.BAGR8888 => new Pixel8Codec(endian, 4, PixelChannel.B, PixelChannel.A, PixelChannel.G, PixelChannel.R),
            PixelFormatType.RGB565 => new Packed16Codec(endian, (PixelChannel.R, 5), (PixelChannel.G, 6), (PixelChannel.B, 5)),
            PixelFormatType.BGR565 => new Packed16Codec(endian, (PixelChannel.B, 5), (PixelChannel.G, 6), (PixelChannel.R, 5)),
            PixelFormatType.ARGB1555 => new Packed16Codec(endian, (PixelChannel.A, 1), (PixelChannel.R, 5), (PixelChannel.G, 5), (PixelChannel.B, 5)),
            PixelFormatType.ABGR1555 => new Packed16Codec(endian, (PixelChannel.A, 1), (PixelChannel.B, 5), (PixelChannel.G, 5), (PixelChannel.R, 5)),
            PixelFormatType.RGBA5551 => new Packed16Codec(endian, (PixelChannel.R, 5), (PixelChannel.G, 5), (PixelChannel.B, 5), (PixelChannel.A, 1)),
            PixelFormatType.BGRA5551 => new Packed16Codec(endian, (PixelChannel.B, 5), (PixelChannel.G, 5), (PixelChannel.R, 5), (PixelChannel.A, 1)),
            PixelFormatType.ARGB4444 => new Packed16Codec(endian, (PixelChannel.A, 4), (PixelChannel.R, 4), (PixelChannel.G, 4), (PixelChannel.B, 4)),
            PixelFormatType.ABGR4444 => new Packed16Codec(endian, (PixelChannel.A, 4), (PixelChannel.B, 4), (PixelChannel.G, 4), (PixelChannel.R, 4)),
            PixelFormatType.RGBA4444 => new Packed16Codec(endian, (PixelChannel.R, 4), (PixelChannel.G, 4), (PixelChannel.B, 4), (PixelChannel.A, 4)),
            PixelFormatType.BGRA4444 => new Packed16Codec(endian, (PixelChannel.B, 4), (PixelChannel.G, 4), (PixelChannel.R, 4), (PixelChannel.A, 4)),
            PixelFormatType.XRGB1555 => new Packed16Codec(endian, (PixelChannel.X, 1), (PixelChannel.R, 5), (PixelChannel.G, 5), (PixelChannel.B, 5)),
            PixelFormatType.XBGR1555 => new Packed16Codec(endian, (PixelChannel.X, 1), (PixelChannel.B, 5), (PixelChannel.G, 5), (PixelChannel.R, 5)),
            PixelFormatType.RGBX5551 => new Packed16Codec(endian, (PixelChannel.R, 5), (PixelChannel.G, 5), (PixelChannel.B, 5), (PixelChannel.X, 1)),
            PixelFormatType.BGRX5551 => new Packed16Codec(endian, (PixelChannel.B, 5), (PixelChannel.G, 5), (PixelChannel.R, 5), (PixelChannel.X, 1)),
            PixelFormatType.XRGB4444 => new Packed16Codec(endian, (PixelChannel.X, 4), (PixelChannel.R, 4), (PixelChannel.G, 4), (PixelChannel.B, 4)),
            PixelFormatType.XBGR4444 => new Packed16Codec(endian, (PixelChannel.X, 4), (PixelChannel.B, 4), (PixelChannel.G, 4), (PixelChannel.R, 4)),
            PixelFormatType.RGBX4444 => new Packed16Codec(endian, (PixelChannel.R, 4), (PixelChannel.G, 4), (PixelChannel.B, 4), (PixelChannel.X, 4)),
            PixelFormatType.BGRX4444 => new Packed16Codec(endian, (PixelChannel.B, 4), (PixelChannel.G, 4), (PixelChannel.R, 4), (PixelChannel.X, 4)),
            PixelFormatType.RGB888 => new Pixel8Codec(endian, 1, PixelChannel.R, PixelChannel.G, PixelChannel.B),
            PixelFormatType.BGR888 => new Pixel8Codec(endian, 1, PixelChannel.B, PixelChannel.G, PixelChannel.R),

            PixelFormatType.X8U24 => new X8U24Codec(endian),
            PixelFormatType.U8 => new U8Codec(endian),
            PixelFormatType.U16 => new U16Codec(endian),
            PixelFormatType.F16 => new F16Codec(endian),
            PixelFormatType.F32 => new F32Codec(endian),
            PixelFormatType.F16x4 => new F16x4Codec(endian),

            PixelFormatType.Indexed4 => throw new NotSupportedException("Indexed4 is not PixelCodec (use IndexedFormat)."),
            PixelFormatType.Indexed8 => throw new NotSupportedException("Indexed8 is not PixelCodec (use IndexedFormat)."),
            PixelFormatType.DXT1 or PixelFormatType.DXT1Opaque or PixelFormatType.DXT5 or PixelFormatType.DXT7 => throw new NotSupportedException("DXT is not PixelCodec."),
            _ => throw new NotSupportedException($"PixelCodec {format} is not supported.")
        };
    }
}