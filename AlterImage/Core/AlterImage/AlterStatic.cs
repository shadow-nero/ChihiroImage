using ChihiroImage.Core.Interfaces;
using ChihiroImage.Core.Factories;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ChihiroImage
{
    public partial class AlterImage
    {
        public static byte[] Unswizzle(byte[] input, int width, int height, PixelFormatType format, ConsoleType console, SwizzleType swizzle)
        {
            var tex = TextureFormatFactory.Create(format, EndianType.LittleEndian);
            var swz = SwizzleFactory.Create(console, swizzle);
            return swz.Unswizzle(input, width, height, tex);
        }
        public byte[] Unswizzle(int width, int height, PixelFormatType format, ConsoleType console, SwizzleType swizzle)
        {
            var tex = TextureFormatFactory.Create(format, Endian);
            var swz = SwizzleFactory.Create(console, swizzle);
            return swz.Unswizzle(ImageData, width, height, tex);
        }
        public byte[] Unswizzle(PixelFormatType format, ConsoleType console, SwizzleType swizzle)
        {
            var tex = TextureFormatFactory.Create(format, Endian);
            var swz = SwizzleFactory.Create(console, swizzle);
            return swz.Unswizzle(ImageData, Width, Height, tex);
        }
        public byte[] Unswizzle(ConsoleType console, SwizzleType swizzle)
        {
            var swz = SwizzleFactory.Create(console, swizzle);
            return swz.Unswizzle(ImageData, Width, Height, TextureFormat);
        }
        public byte[] GetSwizzle(ConsoleType console, SwizzleType swizzle)
        {
            var swz = SwizzleFactory.Create(console, swizzle);
            return swz.Swizzle(ImageData, Width, Height, TextureFormat);
        }
        public byte[] GetSwizzle(byte[] data, ConsoleType console, SwizzleType swizzle)
        {
            var swz = SwizzleFactory.Create(console, swizzle);
            return swz.Swizzle(data, Width, Height, TextureFormat);
        }
        public static byte[] EncodePalette(byte[] paletteRaw, IPixelCodec codec)
        {
            int colors = paletteRaw.Length / 4;
            byte[] rgba = new byte[colors * 4];

            int src = 0;
            int dst = 0;

            for (int i = 0; i < colors; i++)
            {
                codec.EncodePixel(paletteRaw, src, rgba, dst);
                src += codec.BytesPerPixel;
                dst += 4;
            }

            return rgba;
        }
        public static byte[] DecodePalette(byte[] paletteRaw, IPixelCodec codec)
        {
            int colors = paletteRaw.Length / codec.BytesPerPixel;
            byte[] rgba = new byte[colors * 4];

            int src = 0;
            int dst = 0;

            for (int i = 0; i < colors; i++)
            {
                codec.DecodePixel(paletteRaw, src, rgba, dst);
                src += codec.BytesPerPixel;
                dst += 4;
            }

            return rgba;
        }
        public static byte[] GetRgbaBytesFromPng(string pngPath)
        {
            using (Image<Rgba32> image = Image.Load<Rgba32>(pngPath))
            {
                byte[] rgbaBuffer = new byte[image.Width * image.Height * 4];
                image.CopyPixelDataTo(rgbaBuffer);
                return rgbaBuffer;
            }
        }
    }
}
