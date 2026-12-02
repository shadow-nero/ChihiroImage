namespace ChihiroImage;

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

            PixelFormatType.RGB888 => new Pixel8Codec(endian, 1, PixelChannel.R, PixelChannel.G, PixelChannel.B),
            PixelFormatType.BGR888 => new Pixel8Codec(endian, 1, PixelChannel.B, PixelChannel.G, PixelChannel.R),

            PixelFormatType.RGB565 => new RGB565Codec(endian),
            PixelFormatType.BGR565 => new BGR565Codec(endian),
            PixelFormatType.ARGB4444 => new ARGB4444Codec(endian),
            PixelFormatType.BGRA4444 => new BGRA4444Codec(endian),
            PixelFormatType.ARGB1555 => new ARGB1555Codec(endian),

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