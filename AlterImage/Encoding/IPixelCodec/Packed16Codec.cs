using ChihiroImage.Core.Interfaces;

namespace ChihiroImage.Encoding.PixelCodecs;

public sealed class Packed16Codec : IPixelCodec
{
    private readonly (PixelChannel Channel, int Shift, int Mask)[] order;
    private readonly int lowByte;
    private readonly int highByte;

    public int BytesPerPixel => 2;

    public Packed16Codec(EndianType endian, params (PixelChannel Channel, int Bits)[] channels)
    {
        if (channels.Length is < 1 or > 4) throw new ArgumentException("Expected 1 to 4 channels.");

        if (endian == EndianType.LittleEndian)
        {
            lowByte = 0;
            highByte = 1;
        }
        else if (endian == EndianType.BigEndian)
        {
            lowByte = 1;
            highByte = 0;
        }

        order = new (PixelChannel Channel, int Shift, int Mask)[channels.Length];
        int shift = 16;

        for (int i = 0; i < channels.Length; i++)
        {
            var (channel, bits) = channels[i];

            if (!Enum.IsDefined(channel)) throw new ArgumentException($"Invalid channel: {channel}");
            if (bits is < 1 or > 8) throw new ArgumentException($"Invalid channel size: {bits}");

            shift -= bits;

            if (shift < 0) throw new ArgumentException("Channel sizes exceed 16 bits.");

            order[i] = (channel, shift, (1 << bits) - 1);
        }

        if (shift != 0) throw new ArgumentException("Expected exactly 16 bits.");
    }

    public void DecodePixel(byte[] src, int s, byte[] dst, int d)
    {
        int pixel = src[s + lowByte] | (src[s + highByte] << 8);

        dst[d + 0] = 0;
        dst[d + 1] = 0;
        dst[d + 2] = 0;
        dst[d + 3] = 255;

        for (int i = 0; i < order.Length; i++)
        {
            var (channel, shift, mask) = order[i];
            byte value = (byte)((((pixel >> shift) & mask) * 255 + mask / 2) / mask);

            switch (channel)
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
        int pixel = 0;

        for (int i = 0; i < order.Length; i++)
        {
            var (channel, shift, mask) = order[i];
            byte value = channel switch
            {
                PixelChannel.R => src[s + 0],
                PixelChannel.G => src[s + 1],
                PixelChannel.B => src[s + 2],
                PixelChannel.A => src[s + 3],
                PixelChannel.X => 255,
                _ => throw new NotSupportedException()
            };

            int encoded = (value * mask + 127) / 255;

            pixel |= encoded << shift;
        }

        dst[d + lowByte] = (byte)(pixel & 0xFF);
        dst[d + highByte] = (byte)(pixel >> 8);
    }
}