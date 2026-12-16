using ChihiroImage.Core.Interfaces;

namespace ChihiroImage
{
    public partial class AlterImage
    {
        public byte[] Encode(byte[] rgbaData, int width, int height)
        {
            var encoded = TextureFormat switch
            {
                IDirectFormat direct => direct.Encode(rgbaData, width, height),
                IIndexedFormat index => index.Encode(rgbaData, width, height, out Palette),
                ICompression comp => comp.Encode(rgbaData, width, height, CompressionQuality.Fast),
                _ => throw new NotSupportedException("Texture format not supported for Encode.")
            };

            return Swizzle.Swizzle(encoded, width, height, TextureFormat);
        }
        public byte[] Encode()
        {
            var encoded = TextureFormat switch
            {
                IDirectFormat direct => direct.Encode(ImageData, Width, Height),
                IIndexedFormat index => index.Encode(ImageData, Width, Height, out Palette),
                ICompression comp => comp.Encode(ImageData, Width, Height, CompressionQuality.Fast),
                _ => throw new NotSupportedException("Texture format not supported for Encode.")
            };

            if (TextureFormat is IIndexedFormat)
            {

                Palette = EncodePalette(Palette, PaletteCodec);
            }

            return Swizzle.Swizzle(encoded, Width, Height, TextureFormat);
        }
        public byte[] GetSwizzleBytes(byte[] input, int width, int height)
        {
            return Swizzle.Swizzle(input, width, height, TextureFormat);
        }
    }
}
