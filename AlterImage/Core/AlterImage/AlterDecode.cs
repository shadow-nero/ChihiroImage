using ChihiroImage.Core.Interfaces;

namespace ChihiroImage
{
    public partial class AlterImage
    {
        public byte[] Decode(byte[]? paletteRaw = null)
        {
            var dataDeSwizzle = Swizzle.Unswizzle(ImageData, Width, Height, TextureFormat);
            byte[]? decodedPalette = null;

            if (TextureFormat is IIndexedFormat)
            {
                if (paletteRaw == null) throw new ArgumentNullException(nameof(paletteRaw), "Indexed formatting requires a palette.");
                decodedPalette = DecodePalette(paletteRaw, PaletteCodec);
            }

            return TextureFormat switch
            {
                IDirectFormat direct => direct.Decode(dataDeSwizzle, Width, Height),
                ICompression comp => comp.Decode(dataDeSwizzle, Width, Height),
                IIndexedFormat index => index.Decode(dataDeSwizzle, Width, Height, decodedPalette),
                _ => throw new NotSupportedException("Texture format not supported for Decode.")
            };
        }
        public byte[] Decode(byte[] input, int width, int height, byte[]? paletteRaw = null)
        {
            var data = Swizzle.Unswizzle(input, width, height, TextureFormat);

            byte[]? decodedPalette = null;

            if (TextureFormat is IIndexedFormat)
            {
                if (paletteRaw == null) throw new ArgumentNullException(nameof(paletteRaw), "Indexed formatting requires a palette.");
                decodedPalette = DecodePalette(paletteRaw, PaletteCodec);
            }

            return TextureFormat switch
            {
                IDirectFormat direct => direct.Decode(data, width, height),
                ICompression comp => comp.Decode(data, width, height),
                IIndexedFormat index => index.Decode(data, width, height, decodedPalette),
                _ => throw new NotSupportedException("Texture format not supported for Decode.")
            };
        }
        public byte[] GetUnSwizzleBytes(byte[] input, int width, int height)
        {
            return Swizzle.Unswizzle(input, width, height, TextureFormat);
        }
    }
}
