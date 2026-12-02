namespace ChihiroImage.ChihiroImage.Encoding.Compression.CompressionHelpers
{
    public class PixelBlock4x4
    {
        public ColorRgba32 p00, p10, p20, p30;
        public ColorRgba32 p01, p11, p21, p31;
        public ColorRgba32 p02, p12, p22, p32;
        public ColorRgba32 p03, p13, p23, p33;

        public PixelBlock4x4(byte[] data)
        {
            if (data.Length != 64) throw new ArgumentException("The array must contain exactly 64 bytes (16 RGBA pixels).");

            p00 = new ColorRgba32(data[0], data[1], data[2], data[3]);
            p10 = new ColorRgba32(data[4], data[5], data[6], data[7]);
            p20 = new ColorRgba32(data[8], data[9], data[10], data[11]);
            p30 = new ColorRgba32(data[12], data[13], data[14], data[15]);

            p01 = new ColorRgba32(data[16], data[17], data[18], data[19]);
            p11 = new ColorRgba32(data[20], data[21], data[22], data[23]);
            p21 = new ColorRgba32(data[24], data[25], data[26], data[27]);
            p31 = new ColorRgba32(data[28], data[29], data[30], data[31]);

            p02 = new ColorRgba32(data[32], data[33], data[34], data[35]);
            p12 = new ColorRgba32(data[36], data[37], data[38], data[39]);
            p22 = new ColorRgba32(data[40], data[41], data[42], data[43]);
            p32 = new ColorRgba32(data[44], data[45], data[46], data[47]);

            p03 = new ColorRgba32(data[48], data[49], data[50], data[51]);
            p13 = new ColorRgba32(data[52], data[53], data[54], data[55]);
            p23 = new ColorRgba32(data[56], data[57], data[58], data[59]);
            p33 = new ColorRgba32(data[60], data[61], data[62], data[63]);
        }
        public static ColorRgba32[,] GetBlockRGBA(byte[] rgba, int width, int height, int bx, int by)
        {
            ColorRgba32[,] block = new ColorRgba32[4, 4];

            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 4; x++)
                {
                    int px = Math.Min(bx + x, width - 1);
                    int py = Math.Min(by + y, height - 1);
                    int index = (py * width + px) * 4;

                    block[x, y] = new ColorRgba32(
                        rgba[index],
                        rgba[index + 1],
                        rgba[index + 2],
                        rgba[index + 3]
                    );
                }
            }

            return block;
        }
        public static byte[] ExtractBlock4x4(byte[] data, int width, int height, int startX, int startY)
        {
            var block = new byte[64]; // 16 pixels * 4 bytes RGBA
            for (int y = 0; y < 4; y++)
            {
                int py = startY + y;
                for (int x = 0; x < 4; x++)
                {
                    int px = startX + x;
                    int blockOffset = (y * 4 + x) * 4;

                    if (px < width && py < height)
                    {
                        int srcOffset = (py * width + px) * 4;
                        block[blockOffset] = data[srcOffset];         // R
                        block[blockOffset + 1] = data[srcOffset + 1]; // G
                        block[blockOffset + 2] = data[srcOffset + 2]; // B
                        block[blockOffset + 3] = data[srcOffset + 3]; // A
                    }
                    else
                    {
                        block[blockOffset] = 0;
                        block[blockOffset + 1] = 0;
                        block[blockOffset + 2] = 0;
                        block[blockOffset + 3] = 0;
                    }
                }
            }
            return block;
        }
    }
}