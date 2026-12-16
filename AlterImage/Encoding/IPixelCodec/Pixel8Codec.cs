using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class Pixel8Codec : IPixelCodec
{
    private readonly PixelChannel[] order;

    public int BytesPerPixel => order.Length;

    public Pixel8Codec(EndianType endian, int unitBytes, params PixelChannel[] channels)
    {
        ArgumentNullException.ThrowIfNull(channels);

        if (channels.Length is < 1 or > 4) throw new ArgumentException("Expected 1 to 4 channels.");
        if (unitBytes < 1 || channels.Length % unitBytes != 0) throw new ArgumentException("Invalid endian unit size.");

        order = (PixelChannel[])channels.Clone();

        foreach (var channel in order)
        {
            if (!Enum.IsDefined(channel)) throw new ArgumentException($"Invalid channel: {channel}");
        }

        if (endian == EndianType.LittleEndian)
        {
            for (int i = 0; i < order.Length; i += unitBytes)
                Array.Reverse(order, i, unitBytes);
        }
        else if (endian != EndianType.BigEndian)
        {
            throw new ArgumentOutOfRangeException(nameof(endian));
        }
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        dst[d + 0] = 0;
        dst[d + 1] = 0;
        dst[d + 2] = 0;
        dst[d + 3] = 255;

        for (int i = 0; i < order.Length; i++)
        {
            byte value = src[s + i];

            switch (order[i])
            {
                case PixelChannel.R:
                    dst[d + 0] = value;
                    break;
                case PixelChannel.G:
                    dst[d + 1] = value;
                    break;
                case PixelChannel.B:
                    dst[d + 2] = value;
                    break;
                case PixelChannel.A:
                    dst[d + 3] = value;
                    break;
                case PixelChannel.X:
                    break;
            }
        }
    }

    public void EncodePixel(byte[] src, int s, byte[] dst, int d)
    {
        for (int i = 0; i < order.Length; i++)
        {
            dst[d + i] = order[i] switch
            {
                PixelChannel.R => src[s + 0],
                PixelChannel.G => src[s + 1],
                PixelChannel.B => src[s + 2],
                PixelChannel.A => src[s + 3],
                PixelChannel.X => 255,
                _ => throw new NotSupportedException()
            };
        }
    }
}
