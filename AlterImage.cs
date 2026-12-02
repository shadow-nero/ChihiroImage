namespace ChihiroImage;

public partial class AlterImage
{
    public ITextureFormat TextureFormat { get; private set; }
    public ISwizzle Swizzle { get; private set; }
    public EndianType Endian { get; private set; } = EndianType.LittleEndian;
    public ConsoleType Console { get; private set; } = ConsoleType.None;
    public SwizzleType SwizzleType { get; private set; } = SwizzleType.None;
    private IPixelCodec? PaletteCodec;
    private PixelFormatType? PaletteFormat;
    public int Width { get; set; }
    public int Height { get; set; }
    public byte[] ImageData { get; set; }
    public byte[]? Palette;

    public AlterImage()
    {
        TextureFormat = TextureFormatFactory.Create(PixelFormatType.RGBA8888, Endian);
        Swizzle = SwizzleFactory.Create(ConsoleType.None, SwizzleType.None);
        ImageData = [];
    }
    public AlterImage(int width, int height) : this()
    {
        Width = width;
        Height = height;
    }
    public AlterImage(byte[] Inputdata, int width, int height) : this(width, height)
    {
        ImageData = Inputdata;
    }
    public AlterImage SetConsole(ConsoleType console)
    {
        Console = console;
        TryUpdateSwizzle();
        return this;
    }
    public ITextureFormat GetTextureFormat()
    {
        return TextureFormat;
    }
    public AlterImage SetData(byte[] imageData)
    {
        ImageData = imageData;
        return this;
    }
    public AlterImage SetSwizzleType(SwizzleType swizzleType)
    {
        SwizzleType = swizzleType;
        TryUpdateSwizzle();
        return this;
    }

    public AlterImage SetTextureFormat(PixelFormatType format)
    {
        TextureFormat = TextureFormatFactory.Create(format, Endian);

        if (TextureFormat is not IIndexedFormat)
        {
            PaletteFormat = null;
            PaletteCodec = null;
        }

        return this;
    }

    public AlterImage SetEndian(EndianType endian)
    {
        if (Endian == endian) return this;
        TextureFormat = TextureFormatFactory.Create(TextureFormat.Format, endian);
        if (PaletteFormat.HasValue) PaletteCodec = PixelCodecFactory.Create(PaletteFormat.Value, endian);

        Endian = endian;
        return this;
    }

    public AlterImage SetPaletteFormat(PixelFormatType format)
    {
        if (TextureFormat is not IIndexedFormat) throw new InvalidOperationException("Palette is only supported for Indexed formats.");

        PaletteCodec = PixelCodecFactory.Create(format, Endian);
        PaletteFormat = format;

        return this;
    }
    public int GetBitsPerPixel()
    {
        return TextureFormat.BitsPerPixel;
    }

    private void TryUpdateSwizzle()
    {
        Swizzle = SwizzleFactory.Create(Console, SwizzleType);
    }
    public byte[] GetEncodeMipmap(int mipmap)
    {
        int mipWidth = Math.Max(1, Width >> mipmap);
        int mipHeight = Math.Max(1, Height >> mipmap);

        var mipData = GenerateMipmapData(ImageData, Width, Height, mipWidth, mipHeight);

        byte[] encoded = TextureFormat switch
        {
            IDirectFormat direct => direct.Encode(mipData, mipWidth, mipHeight),
            IIndexedFormat index => index.Encode(mipData, mipWidth, mipHeight, out Palette),
            ICompression comp => comp.Encode(mipData, mipWidth, mipHeight, CompressionQuality.Fast),
            _ => throw new NotSupportedException("Formato de textura não suportado para Encode.")
        };

        return Swizzle.Swizzle(encoded, mipWidth, mipHeight, TextureFormat);
    }
    public Image<Rgba32> GetImageSharp()
    {
        return ToImageSharp(ImageData, Width, Height);
    }

    public static Image<Rgba32> ToImageSharp(byte[] data, int width, int height)
    {
        var image = new Image<Rgba32>(width, height);

        int index = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte r = data[index++];
                byte g = data[index++];
                byte b = data[index++];
                byte a = data[index++];
                image[x, y] = new Rgba32(r, g, b, a);
            }
        }

        return image;
    }

    private static byte[] GenerateMipmapData(byte[] src, int srcW, int srcH, int dstW, int dstH)
    {
        byte[] dst = new byte[dstW * dstH * 4];

        for (int y = 0; y < dstH; y++)
        {
            float gy = (float)(y + 0.5f) * srcH / dstH - 0.5f;

            int y0 = (int)MathF.Floor(gy);
            int y1 = Math.Min(y0 + 1, srcH - 1);

            float wy = gy - y0;
            if (y0 < 0) { y0 = 0; wy = 0; }

            for (int x = 0; x < dstW; x++)
            {
                float gx = (float)(x + 0.5f) * srcW / dstW - 0.5f;

                int x0 = (int)MathF.Floor(gx);
                int x1 = Math.Min(x0 + 1, srcW - 1);

                float wx = gx - x0;
                if (x0 < 0) { x0 = 0; wx = 0; }

                int p00 = (y0 * srcW + x0) * 4;
                int p10 = (y0 * srcW + x1) * 4;
                int p01 = (y1 * srcW + x0) * 4;
                int p11 = (y1 * srcW + x1) * 4;

                int di = (y * dstW + x) * 4;

                for (int c = 0; c < 4; c++)
                {
                    float c00 = src[p00 + c];
                    float c10 = src[p10 + c];
                    float c01 = src[p01 + c];
                    float c11 = src[p11 + c];

                    float cx0 = c00 + (c10 - c00) * wx;
                    float cx1 = c01 + (c11 - c01) * wx;

                    dst[di + c] = (byte)(cx0 + (cx1 - cx0) * wy);
                }
            }
        }

        return dst;
    }
}