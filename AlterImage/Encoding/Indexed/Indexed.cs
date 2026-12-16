using ChihiroImage.Core.Interfaces;
using ChihiroImage.Encoding.Compression.Helpers;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Processing.Processors.Quantization;

namespace ChihiroImage.Encoding.Indexed;

public class Indexed : IIndexedFormat
{
    public string Name => $"Indexed{BitsPerPixel}";
    public PixelFormatType Format { get; }
    public int BitsPerPixel { get; }
    public int BytePerPixel { get;  }

    public Indexed(int bitsPerPixel)
    {
        if (bitsPerPixel != 4 && bitsPerPixel != 8) throw new ArgumentException("Only 4 or 8 bits per pixel supported.");
        Format = bitsPerPixel == 4 ? PixelFormatType.Indexed4 : PixelFormatType.Indexed8;
        BitsPerPixel = bitsPerPixel;
        BytePerPixel = 1;
    }
    public byte[] Decode(byte[] data, int width, int height, byte[]? Palette = null)
    {
        var pixels = new byte[width * height * 4];
        int ColorCount = Palette.Length / 4;
        var colors = new ColorRgba32[ColorCount];

        for (int i = 0; i < ColorCount; i++)
        {
            colors[i] = new ColorRgba32(
                Palette[i * 4 + 0],
                Palette[i * 4 + 1],
                Palette[i * 4 + 2],
                Palette[i * 4 + 3]
            );
        }

        int pixelIndex = 0;
        int byteIndex = 0;

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width;)
            {
                if (BitsPerPixel == 8)
                {
                    byte index = data[byteIndex++];
                    WriteColor(pixels, pixelIndex, colors[index]);
                    pixelIndex += 4;
                    x++;
                }
                else // 4bpp
                {
                    byte b = data[byteIndex++];

                    byte index1 = (byte)(b & 0x0F);
                    WriteColor(pixels, pixelIndex, colors[index1]);
                    pixelIndex += 4;
                    x++;

                    if (x < width)
                    {
                        byte index2 = (byte)((b >> 4) & 0x0F);
                        WriteColor(pixels, pixelIndex, colors[index2]);
                        pixelIndex += 4;
                        x++;
                    }
                }
            }
        }

        return pixels;
    }
    public byte[] Encode(byte[] rgbaData, int width, int height, out byte[] paletteBytes)
    {
        int colorCount = BitsPerPixel == 4 ? 16 : 256;

        using var image = Image.LoadPixelData<Rgba32>(rgbaData, width, height);

        var quantizer = new WuQuantizer(new QuantizerOptions { MaxColors = colorCount });
        using var quantized = image.Clone(ctx => ctx.Quantize(quantizer));

        var paletteList = new List<Rgba32>(colorCount);
        var indexedOutput = new List<byte>();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width;)
            {
                var color = quantized[x, y];

                int palIndex = paletteList.IndexOf(color);
                if (palIndex == -1)
                {
                    if (paletteList.Count >= colorCount) throw new Exception($"More than {colorCount} colors were generated.");
                    paletteList.Add(color);
                    palIndex = paletteList.Count - 1;
                }

                if (BitsPerPixel == 8)
                {
                    indexedOutput.Add((byte)palIndex);
                    x++;
                }
                else // 4bpp
                {
                    int palIndex1 = palIndex;
                    x++;

                    int palIndex2 = 0;
                    if (x < width)
                    {
                        var color2 = quantized[x, y];
                        palIndex2 = paletteList.IndexOf(color2);
                        if (palIndex2 == -1)
                        {
                            if (paletteList.Count >= colorCount) throw new Exception($"More than {colorCount} colors were generated.");
                            paletteList.Add(color2);
                            palIndex2 = paletteList.Count - 1;
                        }
                        x++;
                    }

                    byte packed = (byte)((palIndex2 << 4) | palIndex1);
                    indexedOutput.Add(packed);
                }
            }
        }

        paletteBytes = new byte[colorCount * 4];
        for (int i = 0; i < paletteList.Count; i++)
        {
            paletteBytes[i * 4 + 0] = paletteList[i].R;
            paletteBytes[i * 4 + 1] = paletteList[i].G;
            paletteBytes[i * 4 + 2] = paletteList[i].B;
            paletteBytes[i * 4 + 3] = paletteList[i].A;
        }
        return indexedOutput.ToArray();
    }
    private void WriteColor(byte[] target, int offset, ColorRgba32 color)
    {
        target[offset + 0] = color.r;
        target[offset + 1] = color.g;
        target[offset + 2] = color.b;
        target[offset + 3] = color.a;
    }
}